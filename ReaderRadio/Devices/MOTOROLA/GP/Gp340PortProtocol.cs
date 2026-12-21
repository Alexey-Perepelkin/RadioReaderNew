using System;
using System.Threading;
using ReaderRadio.Utils;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Реализация протокола SBEP (Serial Bus Expansion Protocol) для обмена данными
    /// с радиостанциями Motorola серии GP (GP340 / GP360 / GP380).
    /// </summary>
    internal class Gp340PortProtocol : IDisposable
    {
        private readonly WinApiSerialPort _port;

        public Gp340PortProtocol(string portName)
        {
            _port = new WinApiSerialPort(portName);
        }

        /// <summary>
        /// Открывает порт на скорости 9600 бод и подает питание на программатор Motorola (DTR=1, RTS=0).
        /// </summary>
        public void Open()
        {
            _port.Open(baudRate: 9600);
            _port.SetControlLines(dtrEnable: true, rtsEnable: false, stabilizeDelayMs: 120);
        }

        /// <summary>
        /// Отключает питание программатора и закрывает COM-порт.
        /// </summary>
        public void Close()
        {
            _port.Close();
        }

        /// <summary>
        /// Реализация IDisposable для автоматического освобождения порта в блоке using.
        /// </summary>
        public void Dispose()
        {
            Close();
        }

        /// <summary>
        /// Переводит микроконтроллер радиостанции в сервисный режим программирования по шине SBEP.
        /// </summary>
        public void InitSession()
        {
            _port.PurgeBuffers();

            // 1. Аппаратный импульс BREAK (55 мс) — сигнал «Внимание!» для процессора рации
            _port.SendBreak(55);
            Thread.Sleep(15);

            // 2. Отправляем пакет пробуждения (Wake-up frame) и сбрасываем ответ
            _port.Write(new byte[] { 0x00, 0x12, 0x01, 0x06, 0x02 });
            Thread.Sleep(50);
            _port.Read(32);

            // 3. Трехэтапное рукопожатие (команда 0xF2 с подкодами 0x00, 0x01, 0x02)
            foreach (byte sub in new byte[] { 0x00, 0x01, 0x02 })
            {
                byte[] r = SendFrame(new byte[] { 0xF2, 0x11, sub }, 70);
                // Байт 0x50 — положительное подтверждение (ACK) от радиостанции
                if (r != null && r.Length > 1 && r[0] == 0x50)
                    SendAck();
            }
        }

        /// <summary>
        /// Считывает блок памяти EEPROM заданной длины по указанному смещению.
        /// </summary>
        /// <param name="offset">Смещение относительно базы 0x010000 (например, 0x0180 или 0x0440).</param>
        /// <param name="length">Количество байтов для чтения (от 1 до 255).</param>
        public byte[] ReadExtBlock(ushort offset, byte length)
        {
            // Формируем 24-битный адрес памяти EEPROM: базовый адрес 0x010000 + offset
            byte a2 = (byte)(0x01 + ((offset >> 8) & 0xFF)); // Старший байт смещения
            byte a1 = (byte)(offset & 0xFF);                 // Младший байт смещения

            // Время ожидания пропорционально размеру запрашиваемого блока
            int waitMs = 60 + (int)(length * 1.2);

            // Делаем до 3 попыток чтения на случай сбоев или помех на линии
            for (int attempt = 0; attempt < 3; attempt++)
            {
                // Команда 0xF6 = расширенное чтение памяти (Read Extended Memory)
                byte[] resp = SendFrame(new byte[] { 0xF6, 0x11, length, 0x00, a2, a1, 0x00 }, waitMs);

                // Проверяем валидность ответа:
                // resp[0] == 0x50 (ACK), resp[2] == 0x80 (маркер пакета с данными), длина >= 9 байт заголовка + данные
                if (resp != null && resp.Length >= (9 + length) && resp[0] == 0x50 && resp[2] == 0x80)
                {
                    SendAck(); // Подтверждаем рации успешный прием блока
                    byte[] data = new byte[length];
                    Array.Copy(resp, 9, data, 0, length); // Отбрасываем 9 байт служебного заголовка SBEP
                    return data;
                }
                Thread.Sleep(30);
            }
            return null;
        }

        /// <summary>
        /// Отправляет радиостанции байт подтверждения 0x50 (ACK) и вычитывает её ответное эхо.
        /// </summary>
        private void SendAck()
        {
            _port.Write(new byte[] { 0x50 });
            Thread.Sleep(12);
            _port.Read(16);
        }

        /// <summary>
        /// Добавляет контрольную сумму к телу команды, отправляет кадр в линию и отрезает аппаратное эхо.
        /// </summary>
        private byte[] SendFrame(byte[] body, int waitMs)
        {
            _port.PurgeBuffers();

            byte[] req = BuildPacketWithChecksum(body);
            _port.Write(req);
            Thread.Sleep(waitMs);

            byte[] raw = _port.Read(300);
            return StripEcho(raw, req);
        }

        /// <summary>
        /// Вычисляет контрольную сумму SBEP: сумма всех байтов пакета + контрольный байт = 0xFF по младшему байту.
        /// </summary>
        private static byte[] BuildPacketWithChecksum(byte[] body)
        {
            int sum = 0;
            foreach (byte b in body) sum += b;
            byte cs = (byte)((0xFF - (sum & 0xFF)) & 0xFF);

            byte[] req = new byte[body.Length + 1];
            Array.Copy(body, req, body.Length);
            req[req.Length - 1] = cs;
            return req;
        }

        /// <summary>
        /// Отрезает аппаратное эхо программатора.
        /// Поскольку шина SBEP однопроводная (RX и TX объединены), все отправленные байты
        /// мгновенно возвращаются в буфер приема перед ответом самой радиостанции.
        /// </summary>
        private static byte[] StripEcho(byte[] raw, byte[] sentRequest)
        {
            if (raw == null || raw.Length < sentRequest.Length)
                return raw;

            // Проверяем, совпадает ли начало принятого буфера с отправленным запросом
            for (int i = 0; i < sentRequest.Length; i++)
            {
                if (raw[i] != sentRequest[i])
                    return raw;
            }

            // Вырезаем эхо и возвращаем только полезный ответ радиостанции
            byte[] clean = new byte[raw.Length - sentRequest.Length];
            Array.Copy(raw, sentRequest.Length, clean, 0, clean.Length);
            return clean;
        }
    }
}
