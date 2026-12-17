using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Универсальная низкоуровневая обертка над WinAPI (kernel32.dll) для работы с COM-портами
    /// и программаторами (RIB) различных радиостанций (Motorola, Icom, Kenwood и др.).
    /// Реализует IDisposable для гарантированного отключения питания и закрытия порта.
    /// </summary>
    public class WinApiSerialPort : IDisposable
    {
        // Безопасный дескриптор открытого системного файла (COM-порта) в Windows
        private SafeFileHandle _hPort;
        private readonly string _portName;

        #region Импорт функций ядра Windows (kernel32.dll) и системные структуры

        // Открывает COM-порт как файл. Префикс "\\.\" обязателен для портов с номерами выше COM9 (например, COM12).
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            IntPtr lpSecurityAttributes, uint dwCreationDisposition,
            uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        // Считывает текущие настройки скорости, битности и четности порта в структуру DCB
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetCommState(SafeFileHandle hFile, ref DCB lpDCB);

        // Применяет измененные настройки из структуры DCB к физическому порту
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetCommState(SafeFileHandle hFile, ref DCB lpDCB);

        // Задает таймауты ожидания байтов, чтобы программа не зависала при отсутствии ответа от рации
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetCommTimeouts(SafeFileHandle hFile, ref COMMTIMEOUTS lpCommTimeouts);

        // Управляет физическими пинами порта: DTR, RTS (питание программатора) и BREAK (сигнал пробуждения)
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool EscapeCommFunction(SafeFileHandle hFile, uint dwFunc);

        // Очищает аппаратные буферы приема (RX) и передачи (TX) от остаточных байтов
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool PurgeComm(SafeFileHandle hFile, uint dwFlags);

        // Записывает массив байтов в выходной буфер COM-порта
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteFile(
            SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite,
            out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

        // Считывает принятые байты из входного буфера COM-порта
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadFile(
            SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToRead,
            out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

        // Системная структура параметров последовательного порта (Device Control Block)
        [StructLayout(LayoutKind.Sequential)]
        private struct DCB
        {
            public uint DCBlength; public uint BaudRate; public uint Flags; public ushort wReserved;
            public ushort XonLim; public ushort XoffLim; public byte ByteSize; public byte Parity;
            public byte StopBits; public byte XonChar; public byte XoffChar; public byte ErrorChar;
            public byte EofChar; public byte EvtChar; public ushort wReserved1;
        }

        // Системная структура таймаутов чтения/записи (значения в миллисекундах)
        [StructLayout(LayoutKind.Sequential)]
        private struct COMMTIMEOUTS
        {
            public uint ReadIntervalTimeout;
            public uint ReadTotalTimeoutMultiplier;
            public uint ReadTotalTimeoutConstant;
            public uint WriteTotalTimeoutMultiplier;
            public uint WriteTotalTimeoutConstant;
        }

        // Читаемые константы WinAPI вместо «магических чисел»
        private const uint GENERIC_READ_WRITE = 0xC0000000; // Доступ на чтение и запись
        private const uint OPEN_EXISTING = 3;               // Открыть только существующий порт
        private const uint PURGE_RX_TX = 0x000C;            // Очистить оба буфера (RX и TX)
        private const uint SETRTS = 3;                      // Включить линию RTS (+12В)
        private const uint CLRRTS = 4;                      // Выключить линию RTS (-12В)
        private const uint SETDTR = 5;                      // Включить линию DTR (+12В)
        private const uint CLRDTR = 6;                      // Выключить линию DTR (-12В)
        private const uint SETBREAK = 8;                    // Прижать линию данных TX к логическому нулю
        private const uint CLRBREAK = 9;                    // Вернуть линию TX в нормальное состояние

        #endregion

        public WinApiSerialPort(string portName)
        {
            _portName = portName;
        }

        /// <summary>
        /// Открывает COM-порт и настраивает параметры передачи (по умолчанию 9600 8-N-1).
        /// </summary>
        public void Open(uint baudRate = 9600, byte byteSize = 8, byte parity = 0, byte stopBits = 0)
        {
            _hPort = CreateFile("\\\\.\\" + _portName, GENERIC_READ_WRITE, 0, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (_hPort.IsInvalid)
                throw new Exception($"Не удалось открыть порт {_portName}. Возможно, он занят другой программой.");

            // Настраиваем скорость и формат кадра
            DCB dcb = new DCB { DCBlength = (uint)Marshal.SizeOf(typeof(DCB)) };
            GetCommState(_hPort, ref dcb);
            dcb.BaudRate = baudRate;
            dcb.ByteSize = byteSize;
            dcb.Parity = parity;     // 0 = без четности (NOPARITY), 1 = Odd, 2 = Even
            dcb.StopBits = stopBits; // 0 = 1 стоп-бит (ONESTOPBIT), 2 = 2 стоп-бита
            SetCommState(_hPort, ref dcb);

            // Устанавливаем стандартные таймауты по умолчанию
            SetTimeouts(intervalMs: 20, multiplierMs: 2, constantMs: 100);
        }

        /// <summary>
        /// Настраивает таймауты ожидания ответа от радиостанции.
        /// </summary>
        public void SetTimeouts(uint intervalMs, uint multiplierMs, uint constantMs)
        {
            COMMTIMEOUTS t = new COMMTIMEOUTS
            {
                ReadIntervalTimeout = intervalMs,          // Макс. пауза между соседними байтами в одном пакете
                ReadTotalTimeoutMultiplier = multiplierMs, // Множитель на каждый ожидаемый байт
                ReadTotalTimeoutConstant = constantMs      // Базовый таймаут ожидания начала ответа
            };
            SetCommTimeouts(_hPort, ref t);
        }

        /// <summary>
        /// Управляет линиями DTR и RTS для подачи питания на схему программатора (RIB).
        /// </summary>
        /// <param name="dtrEnable">Включить ли линию DTR.</param>
        /// <param name="rtsEnable">Включить ли линию RTS.</param>
        /// <param name="stabilizeDelayMs">Пауза в мс для зарядки конденсаторов программатора.</param>
        public void SetControlLines(bool dtrEnable, bool rtsEnable, int stabilizeDelayMs = 100)
        {
            EscapeCommFunction(_hPort, dtrEnable ? SETDTR : CLRDTR);
            EscapeCommFunction(_hPort, rtsEnable ? SETRTS : CLRRTS);

            if (stabilizeDelayMs > 0)
                Thread.Sleep(stabilizeDelayMs);
        }

        /// <summary>
        /// Генерирует аппаратный импульс BREAK заданной длительности (в миллисекундах).
        /// Используется для перевода процессора рации в режим программирования.
        /// </summary>
        public void SendBreak(int durationMs)
        {
            EscapeCommFunction(_hPort, SETBREAK);
            Thread.Sleep(durationMs);
            EscapeCommFunction(_hPort, CLRBREAK);
        }

        /// <summary>
        /// Очищает буферы приема и передачи порта от случайных байтов и помех.
        /// </summary>
        public void PurgeBuffers()
        {
            PurgeComm(_hPort, PURGE_RX_TX);
        }

        /// <summary>
        /// Отправляет массив байтов в COM-порт.
        /// </summary>
        public void Write(byte[] data)
        {
            WriteFile(_hPort, data, (uint)data.Length, out _, IntPtr.Zero);
        }

        /// <summary>
        /// Читает доступные байты из входного буфера порта (не более maxLen).
        /// Возвращает null, если за время таймаута ни одного байта не пришло.
        /// </summary>
        public byte[] Read(int maxLen)
        {
            byte[] buf = new byte[maxLen];
            if (ReadFile(_hPort, buf, (uint)maxLen, out uint bytesRead, IntPtr.Zero) && bytesRead > 0)
            {
                byte[] res = new byte[bytesRead];
                Array.Copy(buf, res, (int)bytesRead);
                return res;
            }
            return null;
        }

        /// <summary>
        /// Снимает питание с программатора и освобождает системный дескриптор порта.
        /// </summary>
        public void Close()
        {
            if (_hPort != null && !_hPort.IsClosed)
            {
                SetControlLines(false, false, stabilizeDelayMs: 0);
                _hPort.Close();
            }
        }

        public void Dispose() => Close();
    }
}
