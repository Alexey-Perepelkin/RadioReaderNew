using System;
using System.Text;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Общие утилиты для разбора сырых массивов байтов (EEPROM / Codeplug) различных радиостанций.
    /// </summary>
    public static class ByteParserUtils
    {
        /// <summary>
        /// Извлекает печатную ASCII-строку из массива байтов.
        /// Чтение останавливается при встрече нулевого байта (0x00), пустой ячейки (0xFF) или непечатного символа.
        /// </summary>
        public static string ExtractAscii(byte[] buffer, int offset, int maxLength)
        {
            if (buffer == null || offset < 0 || offset + maxLength > buffer.Length)
                return string.Empty;

            var sb = new StringBuilder(maxLength);
            for (int i = 0; i < maxLength; i++)
            {
                byte b = buffer[offset + i];
                // Диапазон печатных символов ASCII: от пробела (0x20) до тильды '~' (0x7E)
                if (b >= 0x20 && b <= 0x7E)
                    sb.Append((char)b);
                else if (b == 0x00 || b == 0xFF)
                    break;
            }
            return sb.ToString().Trim();
        }

        /// <summary>
        /// Проверяет, является ли участок памяти незапрограммированным (заполнен только 0xFF или 0x00).
        /// </summary>
        public static bool IsEmptyBlock(byte[] buffer, int offset, int length)
        {
            if (buffer == null || offset < 0 || offset + length > buffer.Length)
                return true;

            for (int i = 0; i < length; i++)
            {
                if (buffer[offset + i] != 0xFF && buffer[offset + i] != 0x00)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Читает 32-битное беззнаковое целое число в формате Big-Endian (старший байт идет первым).
        /// </summary>
        public static uint ReadUInt32BigEndian(byte[] buffer, int offset)
        {
            return (uint)((buffer[offset] << 24) |
                          (buffer[offset + 1] << 16) |
                          (buffer[offset + 2] << 8) |
                           buffer[offset + 3]);
        }

        /// <summary>
        /// Читает 16-битное беззнаковое целое число в формате Big-Endian.
        /// </summary>
        public static ushort ReadUInt16BigEndian(byte[] buffer, int offset)
        {
            return (ushort)((buffer[offset] << 8) | buffer[offset + 1]);
        }

        /// <summary>
        /// Декодирует частоту из двоично-десятичного формата (Packed BCD, младший байт первый),
        /// который часто применяется в радиостанциях Icom и Kenwood, и возвращает значение в МГц.
        /// </summary>
        public static double DecodeBcdFrequencyMhz(byte[] buffer, int offset, int byteCount = 4)
        {
            if (IsEmptyBlock(buffer, offset, byteCount))
                return 0;

            long hz = 0;
            long multiplier = 1;
            for (int i = 0; i < byteCount; i++)
            {
                byte b = buffer[offset + i];
                int low = b & 0x0F;         // Младшая цифра (полубайт)
                int high = (b >> 4) & 0x0F; // Старшая цифра (полубайт)

                // В BCD каждая цифра не может быть больше 9
                if (low > 9 || high > 9)
                    return 0;

                hz += (low * multiplier) + (high * multiplier * 10);
                multiplier *= 100;
            }
            return Math.Round(hz / 1_000_000.0, 5);
        }
    }
}
