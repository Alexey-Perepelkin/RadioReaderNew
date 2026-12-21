using System;
using System.Collections.Generic;
using System.Globalization;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Парсер дампов памяти EEPROM для радиостанций Motorola GP340 (платформа Waris).
    /// </summary>
    internal static class MotorolaGpMemoryParser
    {
        /// <summary>
        /// Извлекает серийный номер и номер модели из 128-байтного буфера информации (адреса 0x0180..0x01FF).
        /// </summary>
        public static (string Model, string SerialNumber) ParseRadioInfo(byte[] idBuf)
        {
            if (idBuf == null || idBuf.Length < 0x18 + 10)
                return ("GP340", "Unknown");

            // По смещению 0x0E (14-й байт) лежат 10 символов серийного номера в кодировке ASCII
            string serial = ByteParserUtils.ExtractAscii(idBuf, offset: 0x0E, maxLength: 10);

            // По смещению 0x18 (24-й байт) лежат 10 символов номера модели (например, MDH25KDC9AN3)
            string model = ByteParserUtils.ExtractAscii(idBuf, offset: 0x18, maxLength: 10);

            if (string.IsNullOrEmpty(model)) model = "GP340";
            if (string.IsNullOrEmpty(serial)) serial = "Unknown";

            return (model, serial);
        }

        /// <summary>
        /// Разбирает 256-байтный буфер каналов GP340 (максимум 16 каналов, шаг записи — 15 байт на канал).
        /// </summary>
        public static List<RadioChannel> ParseChannels(byte[] cBuf)
        {
            var result = new List<RadioChannel>();
            if (cBuf == null)
                return result;

            for (int ch = 0; ch < 16; ch++)
            {
                // Начало частотных данных текущего канала: базовое смещение 0x0B + (номер канала * 15 байт)
                int pos = 0x0B + (ch * 15);
                if (pos + 3 >= cBuf.Length)
                    break;

                // Извлекаем 14-битные коэффициенты синтезатора частот (маска 0x3F отсекает 2 старших служебных бита)
                ushort txRaw = (ushort)(((cBuf[pos] & 0x3F) << 8) | cBuf[pos + 1]);
                ushort rxRaw = (ushort)(((cBuf[pos + 2] & 0x3F) << 8) | cBuf[pos + 3]);

                // Если канал симплексный или в поле TX записан служебный флаг — дублируем частоту из RX
                if (txRaw < 6000 && rxRaw >= 6000)
                    txRaw = rxRaw;

                // Проверяем, что коэффициенты попадают в рабочий диапазон VHF (136–174 МГц)
                if (txRaw >= 6000 && txRaw <= 15000 && rxRaw >= 6000 && rxRaw <= 15000)
                {
                    // Формула расчета частоты VHF для Motorola GP: База 103.0 МГц + (Коэффициент * шаг 5 кГц)
                    double txMhz = Math.Round(103.0 + (txRaw * 0.005), 4);
                    double rxMhz = Math.Round(103.0 + (rxRaw * 0.005), 4);

                    // За 4 байта до частот лежат два 16-битных слова субтонов (CTCSS / PL) для передачи и приема
                    string txPl = ParsePlWord((ushort)((cBuf[pos - 4] << 8) | cBuf[pos - 3]));
                    string rxPl = ParsePlWord((ushort)((cBuf[pos - 2] << 8) | cBuf[pos - 1]));

                    // Формируем красивую строку субтона (если TX и RX совпадают — пишем одно число, иначе раздельно)
                    string squelch = string.Empty;
                    if (!string.IsNullOrEmpty(txPl) || !string.IsNullOrEmpty(rxPl))
                    {
                        squelch = txPl == rxPl ? txPl : $"TX:{txPl} RX:{rxPl}".Trim();
                    }

                    result.Add(new RadioChannel
                    {
                        ChannelNumber = (ch + 1).ToString(),
                        ChannelName = $"Канал {ch + 1}",
                        RxFrequency = rxMhz,
                        TxFrequency = txMhz,
                        SquelchCode = squelch
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// Декодирует 16-битное слово аналогового субтона (CTCSS) в частоту в Гц (например, "88.5").
        /// </summary>
        private static string ParsePlWord(ushort word)
        {
            // Младшие 12 бит (0x0FFF) хранят частоту субтона в десятых долях Герца (например, 885 = 88.5 Гц)
            int tenths = word & 0x0FFF;

            // Старшие 4 бита (0xF000) не равны 0, если субтон активен; диапазон стандартных тонов: 60.0 – 260.0 Гц
            if ((word & 0xF000) != 0 && tenths >= 600 && tenths <= 2600)
            {
                return (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }
    }
}
