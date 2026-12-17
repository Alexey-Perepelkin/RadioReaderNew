using System;
using System.Collections.Generic;
using ReaderRadio.Models;
using ReaderRadio.Utils;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Парсер дампов памяти EEPROM для радиостанций Motorola серии GP (платформа Waris: GP340, GP360, GP380).
    /// </summary>
    internal static class MotorolaGpMemoryParser
    {
        /// <summary>
        /// Извлекает серийный номер и номер модели из блока информации о радиостанции (обычно смещение 0x0180).
        /// </summary>
        public static (string Model, string SerialNumber) ParseRadioInfo(byte[] infoBlock)
        {
            if (infoBlock == null || infoBlock.Length < 32)
                return (string.Empty, string.Empty);

            string serial = ByteParserUtils.ExtractAscii(infoBlock, offset: 0, maxLength: 10);
            string model = ByteParserUtils.ExtractAscii(infoBlock, offset: 16, maxLength: 12);

            return (model, serial);
        }

        /// <summary>
        /// Разбирает блок канальных данных (обычно смещение 0x0440) и формирует список активных каналов.
        /// </summary>
        public static List<RadioChannel> ParseChannels(byte[] channelBlock, int maxChannels = 16)
        {
            var channels = new List<RadioChannel>();
            if (channelBlock == null)
                return channels;

            const int recordSize = 16;

            for (int i = 0; i < maxChannels; i++)
            {
                int offset = i * recordSize;
                if (offset + recordSize > channelBlock.Length)
                    break;

                // Пропускаем незапрограммированные каналы (заполнены 0xFF или 0x00)
                if (ByteParserUtils.IsEmptyBlock(channelBlock, offset, recordSize))
                    continue;

                double rxMhz = DecodeWarisFrequency(channelBlock, offset);
                double txMhz = DecodeWarisFrequency(channelBlock, offset + 4);

                if (rxMhz > 0)
                {
                    channels.Add(new RadioChannel
                    {
                        ChannelNumber = (i + 1).ToString(),
                        RxFrequency = rxMhz,
                        TxFrequency = txMhz > 0 ? txMhz : rxMhz
                    });
                }
            }

            return channels;
        }

        /// <summary>
        /// Переводит 32-битное значение частоты из формата Motorola Waris (шаг сетки 5 кГц) в МГц.
        /// </summary>
        private static double DecodeWarisFrequency(byte[] buffer, int offset)
        {
            uint raw = ByteParserUtils.ReadUInt32BigEndian(buffer, offset);
            if (raw == 0 || raw == 0xFFFFFFFF)
                return 0;

            return Math.Round((raw * 5.0) / 1000.0, 5);
        }
    }
}
