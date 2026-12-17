using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;

namespace ReaderRadio.Devices.IcomF3G
{
    /// <summary>
    /// Низкоуровневый протокол клонирования ICOM CI-V (кадры FE FE EE EF ... FD)
    /// для чтения и записи памяти EEPROM радиостанций серии IC-F3G / IC-F4G.
    /// </summary>
    internal class IcomF3GPortProtocol
    {
        private SerialPort _port;
        private readonly string _portName;

        public IcomF3GPortProtocol(string portName)
        {
            _portName = portName;
        }

        /// <summary>
        /// Открывает COM-порт (9600 8-N-1) и подает питание на схему программатора через линии DTR и RTS.
        /// </summary>
        public void Open()
        {
            _port = new SerialPort(_portName, 9600, Parity.None, 8, StopBits.One)
            {
                DtrEnable = true, // Питание программатора (линия DTR)
                RtsEnable = true, // Питание программатора (линия RTS)
                ReadTimeout = 1000,
                WriteTimeout = 500
            };

            _port.Open();
            Thread.Sleep(80); // Пауза на стабилизацию питания программатора
            _port.DiscardInBuffer();
        }

        /// <summary>
        /// Снимает питание с линий порта и корректно закрывает COM-порт.
        /// </summary>
        public void Close()
        {
            if (_port != null)
            {
                if (_port.IsOpen)
                {
                    _port.DtrEnable = false;
                    _port.RtsEnable = false;
                    _port.Close();
                }
                _port.Dispose();
                _port = null;
            }
        }

        /// <summary>
        /// Запрашивает у радиостанции её внутренний 4-байтовый код модели (команда 0xE0 -> ответ 0xE1).
        /// </summary>
        public byte[] IdentifyModel()
        {
            // Код по умолчанию (IC-F3GS), если станция не успела ответить на запрос модели
            var modelBytes = new byte[] { 0x22, 0x51, 0x02, 0x00 };

            // Кадр запроса идентификации модели: [Преамбула FE FE] [Кому EE] [От кого EF] [Команда E0] [4 нулевых байта] [Конец FD]
            var cmdE0 = new byte[] { 0xFE, 0xFE, 0xEE, 0xEF, 0xE0, 0x00, 0x00, 0x00, 0x00, 0xFD };
            _port.Write(cmdE0, 0, cmdE0.Length);
            Thread.Sleep(150);

            int initCount = _port.BytesToRead;
            if (initCount > 0)
            {
                var initBytes = new byte[initCount];
                _port.Read(initBytes, 0, initCount);

                // Ищем в ответе заголовок ответа станции: EF EE E1 + [4 байта модели]
                for (int i = 0; i < initBytes.Length - 8; i++)
                {
                    if (initBytes[i] == 0xEF && initBytes[i + 1] == 0xEE && initBytes[i + 2] == 0xE1)
                    {
                        modelBytes = new byte[]
                        {
                            initBytes[i + 3],
                            initBytes[i + 4],
                            initBytes[i + 5],
                            initBytes[i + 6]
                        };
                        break;
                    }
                }
            }

            return modelBytes;
        }

        /// <summary>
        /// Отправляет команду чтения памяти (0xE2), принимает поток пакетов 0xE4 и собирает полный образ EEPROM (4096 байт).
        /// </summary>
        public byte[] ReadEepromDump(byte[] modelBytes, out int maxAddr)
        {
            // Формируем команду чтения: FE FE EE EF E2 + [4 байта модели] + FD
            var cmdE2 = new List<byte> { 0xFE, 0xFE, 0xEE, 0xEF, 0xE2 };
            cmdE2.AddRange(modelBytes);
            cmdE2.Add(0xFD);
            _port.Write(cmdE2.ToArray(), 0, cmdE2.Count);

            // Вычитываем поток байтов от радиостанции, пока не наступит пауза (idle >= 4 циклов по 50 мс)
            var allBytes = new List<byte>();
            int idle = 0;

            while (idle < 4)
            {
                if (_port.BytesToRead > 0)
                {
                    var buf = new byte[_port.BytesToRead];
                    int read = _port.Read(buf, 0, buf.Length);
                    for (int i = 0; i < read; i++) allBytes.Add(buf[i]);
                    idle = 0;
                }
                else
                {
                    Thread.Sleep(50);
                    if (allBytes.Count > 100) idle++;
                    else if (++idle > 30) break; // Ждем начала передачи максимум 1.5 секунды
                }
            }

            if (allBytes.Count < 100)
                throw new Exception($"Нет ответа от рации ICOM на порту {_portName}. Проверьте питание и кабель.");

            // Заполняем образ памяти пустыми ячейками (0xFF) и разбираем принятые пакеты 0xE4
            var eeprom = Enumerable.Repeat((byte)0xFF, 4096).ToArray();
            maxAddr = 0;
            var pkt = new List<byte>();

            foreach (byte b in allBytes)
            {
                if (b == 0xFE)
                {
                    pkt.Clear(); // Начало нового пакета CI-V
                }
                else if (b == 0xFD)
                {
                    // Конец пакета: проверяем, что это блок данных EEPROM (EF EE E4)
                    if (pkt.Count >= 11 && pkt[0] == 0xEF && pkt[1] == 0xEE && pkt[2] == 0xE4)
                    {
                        // Данные внутри пакета ICOM передаются в виде HEX-строки ASCII (без последних 2 символов контрольной суммы)
                        string ascii = Encoding.ASCII.GetString(pkt.ToArray(), 3, pkt.Count - 5);
                        if (ascii.Length >= 6)
                        {
                            // Первые 4 символа = адрес в памяти (HEX), следующие 2 символа = длина блока (HEX)
                            int addr = Convert.ToInt32(ascii.Substring(0, 4), 16);
                            int len = Convert.ToInt32(ascii.Substring(4, 2), 16);

                            for (int j = 0; j < len && (6 + j * 2 + 1) < ascii.Length; j++)
                            {
                                eeprom[addr + j] = Convert.ToByte(ascii.Substring(6 + j * 2, 2), 16);
                                if (addr + j > maxAddr) maxAddr = addr + j;
                            }
                        }
                    }
                    pkt.Clear();
                }
                else
                {
                    pkt.Add(b);
                }
            }

            return eeprom;
        }

        /// <summary>
        /// Записывает серийный номер в область приветствия (0x0948) и прошивает рабочую область EEPROM в рацию.
        /// (Пригодится на следующем этапе, если нужно будет дописывать серийник в пустую рацию).
        /// </summary>
        public void WriteOpeningSerial(byte[] modelBytes, byte[] eeprom, string serial)
        {
            string padded = serial.PadRight(7, ' ');
            byte[] asciiBytes = Encoding.ASCII.GetBytes(padded);
            for (int k = 0; k < 7; k++) eeprom[0x0948 + k] = asciiBytes[k];
            eeprom[0x094F] = 0x00;
            eeprom[0x0093] = (byte)(eeprom[0x0093] | 0x20); // Включаем флаг отображения приветствия

            _port.DiscardInBuffer();
            var cmdE0 = new byte[] { 0xFE, 0xFE, 0xEE, 0xEF, 0xE0, 0x00, 0x00, 0x00, 0x00, 0xFD };
            _port.Write(cmdE0, 0, cmdE0.Length);
            Thread.Sleep(250);
            _port.DiscardInBuffer();

            // Команда 0xE3 — перевод рации в режим приема прошивки
            var cmdE3 = new List<byte> { 0xFE, 0xFE, 0xEE, 0xEF, 0xE3 };
            cmdE3.AddRange(modelBytes);
            cmdE3.Add(0xFD);
            _port.Write(cmdE3.ToArray(), 0, cmdE3.Count);
            Thread.Sleep(225);

            // Построчная запись блоков по 16 байт (0x10) с расчетом контрольной суммы ICOM
            for (int addr = 0x0070; addr <= 0x0BF0; addr += 16)
            {
                var sb = new StringBuilder();
                sb.AppendFormat("{0:X4}10", addr);
                int sum = ((addr >> 8) & 0xFF) + (addr & 0xFF) + 0x10;

                for (int j = 0; j < 16; j++)
                {
                    byte bVal = eeprom[addr + j];
                    sb.AppendFormat("{0:X2}", bVal);
                    sum += bVal;
                }

                sb.AppendFormat("{0:X2}", (0x100 - (sum & 0xFF)) & 0xFF);

                var frame = new List<byte> { 0xFE, 0xFE, 0xEE, 0xEF, 0xE4 };
                frame.AddRange(Encoding.ASCII.GetBytes(sb.ToString()));
                frame.Add(0xFD);

                _port.Write(frame.ToArray(), 0, frame.Count);
                Thread.Sleep(50);
            }

            // Команда 0xE5 ("Icom Inc.") — завершение записи и проверка ответа E6 00
            var cmdE5 = new byte[] { 0xFE, 0xFE, 0xEE, 0xEF, 0xE5, 0x49, 0x63, 0x6F, 0x6D, 0x20, 0x49, 0x6E, 0x63, 0x2E, 0xFD };
            _port.DiscardInBuffer();
            _port.Write(cmdE5, 0, cmdE5.Length);
            Thread.Sleep(400);

            int cnt = _port.BytesToRead;
            if (cnt > 0)
            {
                var resp = new byte[cnt];
                _port.Read(resp, 0, cnt);
                for (int i = cmdE5.Length; i <= resp.Length - 4; i++)
                {
                    if (resp[i] == 0xEF && resp[i + 1] == 0xEE && resp[i + 2] == 0xE6 && resp[i + 3] == 0x00)
                        return;
                }
            }

            throw new Exception("Рация ICOM не подтвердила завершение записи (E6 00).");
        }
    }
}
