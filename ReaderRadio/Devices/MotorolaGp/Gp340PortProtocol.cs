using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Низкоуровневый протокол SBEP (Serial Bus Expansion Protocol) через WinAPI
    /// для прямого чтения EEPROM радиостанций Motorola GP340.
    /// </summary>
    internal class Gp340PortProtocol
    {
        // Безопасный дескриптор открытого COM-порта в Windows
        private SafeFileHandle _hPort;
        private readonly string _portName;

        #region Импорт функций ядра Windows (kernel32.dll) для прямой работы с COM-портом

        // Открывает COM-порт как системный файл (позволяет работать с портами выше COM9 через префикс \\.\)
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            IntPtr lpSecurityAttributes, uint dwCreationDisposition,
            uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        // Читает текущие настройки скорости и четности порта в структуру DCB
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetCommState(SafeFileHandle hFile, ref DCB lpDCB);

        // Применяет новые настройки скорости и четности к порту
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetCommState(SafeFileHandle hFile, ref DCB lpDCB);

        // Настраивает таймауты ожидания байтов, чтобы программа не зависла при обрыве связи
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetCommTimeouts(SafeFileHandle hFile, ref COMMTIMEOUTS lpCommTimeouts);

        // Управляет физическими линиями порта: DTR, RTS (питание программатора) и BREAK (пробуждение рации)
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool EscapeCommFunction(SafeFileHandle hFile, uint dwFunc);

        // Очищает буферы приема и передачи порта от старого «мусора»
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool PurgeComm(SafeFileHandle hFile, uint dwFlags);

        // Отправляет массив байтов в COM-порт
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteFile(SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

        // Читает принятые байты из буфера COM-порта
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadFile(SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToRead, out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

        // Системная структура параметров последовательного порта (Device Control Block)
        [StructLayout(LayoutKind.Sequential)]
        private struct DCB
        {
            public uint DCBlength; public uint BaudRate; public uint Flags; public ushort wReserved;
            public ushort XonLim; public ushort XoffLim; public byte ByteSize; public byte Parity;
            public byte StopBits; public byte XonChar; public byte XoffChar; public byte ErrorChar;
            public byte EofChar; public byte EvtChar; public ushort wReserved1;
        }

        // Системная структура таймаутов чтения/записи порта (в миллисекундах)
        [StructLayout(LayoutKind.Sequential)]
        private struct COMMTIMEOUTS
        {
            public uint ReadIntervalTimeout; public uint ReadTotalTimeoutMultiplier; public uint ReadTotalTimeoutConstant;
            public uint WriteTotalTimeoutMultiplier; public uint WriteTotalTimeoutConstant;
        }

        #endregion

        public Gp340PortProtocol(string portName)
        {
            _portName = portName;
        }

        /// <summary>
        /// Открывает COM-порт, настраивает 9600 8-N-1 и подает питание на схему программатора (RIB).
        /// </summary>
        public void Open()
        {
            // 0xC0000000 = чтение и запись (GENERIC_READ | GENERIC_WRITE), 3 = открыть существующее устройство (OPEN_EXISTING)
            _hPort = CreateFile("\\\\.\\" + _portName, 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (_hPort.IsInvalid)
                throw new Exception("Не удалось открыть порт " + _portName);

            // Настраиваем параметры протокола Motorola GP: 9600 бод, 8 бит данных, без четности, 1 стоп-бит
            DCB dcb = new DCB { DCBlength = (uint)Marshal.SizeOf(typeof(DCB)) };
            GetCommState(_hPort, ref dcb);
            dcb.BaudRate = 9600;
            dcb.ByteSize = 8;
            dcb.Parity = 0;   // NOPARITY
            dcb.StopBits = 0; // ONESTOPBIT (0 в WinAPI означает 1 стоп-бит)
            SetCommState(_hPort, ref dcb);

            // Таймауты: если рация замолчала на 20 мс между байтами или на 100 мс суммарно — завершаем чтение
            COMMTIMEOUTS t = new COMMTIMEOUTS
            {
                ReadIntervalTimeout = 20,
                ReadTotalTimeoutMultiplier = 2,
                ReadTotalTimeoutConstant = 100
            };
            SetCommTimeouts(_hPort, ref t);

            // Подаем питание на программатор через линии порта:
            // 5 = SETDTR (включить линию DTR), 4 = CLRRTS (сбросить RTS для формирования нужного потенциала)
            EscapeCommFunction(_hPort, 5);
            EscapeCommFunction(_hPort, 4);

            // Даем 120 мс на зарядку конденсаторов и стабилизацию питания программатора
            Thread.Sleep(120);
        }

        /// <summary>
        /// Снимает питание с программатора и корректно закрывает COM-порт.
        /// </summary>
        public void Close()
        {
            if (_hPort != null && !_hPort.IsClosed)
            {
                // 6 = CLRDTR (отключить DTR), 4 = CLRRTS (отключить RTS)
                EscapeCommFunction(_hPort, 6);
                EscapeCommFunction(_hPort, 4);
                _hPort.Close();
            }
        }

        /// <summary>
        /// Переводит процессор радиостанции в сервисный режим программирования по шине SBEP.
        /// </summary>
        public void InitSession()
        {
            // 0x000C = PURGE_RXCLEAR | PURGE_TXCLEAR (очищаем буферы приема и передачи)
            PurgeComm(_hPort, 0x000C);

            // Генерируем импульс BREAK (прижимаем линию данных к нулю на 55 мс) — это аппаратный сигнал «Внимание!» для процессора рации
            EscapeCommFunction(_hPort, 8); // SETBREAK
            Thread.Sleep(55);
            EscapeCommFunction(_hPort, 9); // CLRBREAK
            Thread.Sleep(15);

            // Отправляем пакет пробуждения (Wake-up frame) и вычитываем ответ
            byte[] wake = new byte[] { 0x00, 0x12, 0x01, 0x06, 0x02 };
            WriteFile(_hPort, wake, 5, out _, IntPtr.Zero);
            Thread.Sleep(50);
            ReadRaw(32);

            // Выполняем 3 шага рукопожатия (команды 0xF2 с подкодами 0x00, 0x01, 0x02)
            foreach (byte sub in new byte[] { 0x00, 0x01, 0x02 })
            {
                byte[] r = SendFrame(new byte[] { 0xF2, 0x11, sub }, 70);
                // Байт 0x50 — это положительное подтверждение (ACK) от радиостанции
                if (r != null && r.Length > 1 && r[0] == 0x50)
                    SendAck();
            }
        }

        /// <summary>
        /// Считывает блок памяти EEPROM заданной длины по указанному смещению.
        /// </summary>
        /// <param name="offset">Смещение в памяти (например, 0x0180 для серийника или 0x0440 для каналов).</param>
        /// <param name="length">Количество байтов для чтения (обычно 0x40 = 64 байта).</param>
        public byte[] ReadExtBlock(ushort offset, byte length)
        {
            // Формируем 24-битный адрес памяти в пространстве EEPROM рации (база 0x010000 + offset)
            byte a2 = (byte)(0x01 + ((offset >> 8) & 0xFF)); // Старший байт смещения
            byte a1 = (byte)(offset & 0xFF);                 // Младший байт смещения

            // Рассчитываем время ожидания ответа пропорционально размеру блока
            int waitMs = 60 + (int)(length * 1.2);

            // Делаем до 3 попыток чтения на случай помех на линии
            for (int attempt = 0; attempt < 3; attempt++)
            {
                // Команда 0xF6 = расширенное чтение памяти (Read Extended Memory)
                byte[] resp = SendFrame(new byte[] { 0xF6, 0x11, length, 0x00, a2, a1, 0x00 }, waitMs);

                // Проверяем заголовок ответа: 0x50 (ACK), 0x80 (пакет данных), и достаточную длину (9 байт заголовка + полезные данные)
                if (resp != null && resp.Length >= (9 + length) && resp[0] == 0x50 && resp[2] == 0x80)
                {
                    SendAck(); // Подтверждаем рации, что блок принят без ошибок
                    byte[] data = new byte[length];
                    Array.Copy(resp, 9, data, 0, length); // Вырезаем только полезные данные без служебного заголовка
                    return data;
                }
                Thread.Sleep(30);
            }
            return null;
        }

        /// <summary>
        /// Отправляет байт подтверждения 0x50 (ACK) радиостанции и считывает её эхо.
        /// </summary>
        private void SendAck()
        {
            WriteFile(_hPort, new byte[] { 0x50 }, 1, out _, IntPtr.Zero);
            Thread.Sleep(12);
            ReadRaw(16);
        }

        /// <summary>
        /// Вычисляет контрольную сумму SBEP, отправляет кадр в линию и отрезает аппаратное эхо программатора.
        /// </summary>
        private byte[] SendFrame(byte[] body, int waitMs)
        {
            PurgeComm(_hPort, 0x000C);

            // Считаем контрольную сумму: сумма всех байтов пакета + контрольный байт должны давать 0xFF по младшему байту
            int sum = 0;
            foreach (byte b in body) sum += b;
            byte cs = (byte)((0xFF - (sum & 0xFF)) & 0xFF);
            // Собираем итоговый пакет: [тело команды] + [контрольная сумма]
            byte[] req = new byte[body.Length + 1];
            Array.Copy(body, req, body.Length);
            req[req.Length - 1] = cs;
            WriteFile(_hPort, req, (uint)req.Length, out _, IntPtr.Zero);
            Thread.Sleep(waitMs);
            byte[] raw = ReadRaw(300);
            // Так как шина SBEP однопроводная (RX и TX объединены), программатор всегда возвращает нам наши же отправленные байты (эхо).
            // Проверяем, начинается ли ответ с нашего запроса, и отрезаем его.
            if (raw != null && raw.Length >= req.Length)
            {
                bool match = true;
                for (int i = 0; i < req.Length; i++)
                {
                    if (raw[i] != req[i]) { match = false; break; }
                }
                if (match)
                {
                    byte[] clean = new byte[raw.Length - req.Length];
                    Array.Copy(raw, req.Length, clean, 0, clean.Length);
                    return clean;
                }
            }
            return raw;
        }
        /// 
        /// Читает сырой массив байтов из буфера COM-порта.
        /// 
        private byte[] ReadRaw(int maxLen)
        {
            byte[] buf = new byte[maxLen];
            if (ReadFile(_hPort, buf, (uint)maxLen, out uint r, IntPtr.Zero) && r > 0)
            {
                byte[] res = new byte[r];
                Array.Copy(buf, res, (int)r);
                return res;
            }
            return null;
        }
    }
}