using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.IcomF3G
{
    /// <summary>
    /// Драйвер считывания радиостанций ICOM серии IC-F3G / IC-F4G по COM-порту.
    /// Преобразует сырой дамп EEPROM в стандартный объект ReadRadioResult со списком каналов.
    /// </summary>
    public class IcomF3GReader : IRadioReader
    {
        public string ReaderName => "ICOM IC-F3G / IC-F4G (COM / CI-V)";
        public string Manufacturer => "ICOM";

        public ReadRadioResult Read(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
                return ReadRadioResult.Fail("Не указан COM-порт для подключения.");

            var protocol = new IcomF3GPortProtocol(portName.Trim().ToUpper());
            try
            {
                // 1. Открываем порт и определяем код модели рации
                protocol.Open();
                byte[] modelBytes = protocol.IdentifyModel();
                string modelHex = string.Format("{0:X2} {1:X2} {2:X2} {3:X2}",
                    modelBytes[0], modelBytes[1], modelBytes[2], modelBytes[3]);
                string modelName = MapModelName(modelHex);

                // 2. Вычитываем полный образ памяти EEPROM (4096 байт)
                byte[] eeprom = protocol.ReadEepromDump(modelBytes, out _);

                // 3. Извлекаем серийный номер из области Opening Text (смещение 0x0948, 7 символов ASCII)
                string rawOpening = Encoding.ASCII.GetString(eeprom, 0x0948, 7).Trim('\0', (char)0xFF, ' ');
                string serialNumber = (rawOpening.Length > 0 && rawOpening.All(char.IsDigit))
                    ? rawOpening
                    : "Unknown";

                // 4. Разбираем таблицу из 32 каналов (смещение 0x0240, шаг 20 байт на канал)
                var channels = ParseChannels(eeprom);

                return new ReadRadioResult
                {
                    IsSuccess = true,
                    ModelName = modelName,
                    SerialNumber = serialNumber,
                    Channels = channels
                };
            }
            catch (Exception ex)
            {
                return ReadRadioResult.Fail(ex.Message);
            }
            finally
            {
                // Гарантированно закрываем порт и снимаем питание с программатора
                protocol.Close();
            }
        }

        /// <summary>
        /// Разбирает таблицу каналов ICOM (до 32 каналов, смещение 0x0240, шаг 20 байт на канал).
        /// </summary>
        private List<RadioChannel> ParseChannels(byte[] eeprom)
        {
            var result = new List<RadioChannel>();

            for (int ch = 0; ch < 32; ch++)
            {
                int chAddr = 0x0240 + (ch * 20);
                // 0xFF в первом байте означает конец списка запрограммированных каналов
                if (chAddr + 10 >= eeprom.Length || eeprom[chAddr] == 0xFF)
                    break;

                // Первые 3 байта = частота приема (RX), следующие 3 байта = частота передачи (TX)
                double? rx = DecodeBcdFreq(eeprom, chAddr);
                double? tx = DecodeBcdFreq(eeprom, chAddr + 3);

                if (rx.HasValue)
                {
                    double rxMhz = Math.Round(rx.Value, 4);
                    double txMhz = Math.Round(tx ?? rx.Value, 4);

                    // Смещения +6 и +8 хранят субтоны (CTCSS или DCS) для приема и передачи
                    string rxTone = DecodeTone(eeprom, chAddr + 6);
                    string txTone = DecodeTone(eeprom, chAddr + 8);

                    string squelch = string.Empty;
                    if (!string.IsNullOrEmpty(txTone) || !string.IsNullOrEmpty(rxTone))
                    {
                        squelch = txTone == rxTone
                            ? txTone
                            : $"TX:{txTone} RX:{rxTone}".Trim();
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
        /// Декодирует 3-байтовую BCD-частоту для диапазонов VHF (136–174 МГц) и UHF (400–520 МГц).
        /// </summary>
        private double? DecodeBcdFreq(byte[] b, int offset)
        {
            byte b0 = b[offset], b1 = b[offset + 1], b2 = b[offset + 2];
            if (b0 == 0x00 || b0 == 0xFF) return null;

            // В ICOM байты частоты записаны в двоично-десятичном виде (например: 0x15, 0x18, 0x25 -> "151825" -> 151.825 МГц)
            string hex = string.Format("{0:X2}{1:X2}{2:X2}", b0, b1, b2);
            if (!int.TryParse(hex, out int digits)) return null;

            double freq = digits / 1000.0;
            bool isVhf = freq >= 136.0 && freq <= 174.0;
            bool isUhf = freq >= 400.0 && freq <= 520.0;

            return (isVhf || isUhf) ? (double?)freq : null;
        }

        /// <summary>
        /// Декодирует 2-байтовый субтон CTCSS (например, "88.5") или цифровой код DCS (например, "D023N").
        /// </summary>
        private string DecodeTone(byte[] b, int offset)
        {
            byte t0 = b[offset], t1 = b[offset + 1];
            if ((t0 == 0x00 && t1 == 0x00) || (t0 == 0xFF && t1 == 0xFF))
                return string.Empty;

            // Если старший бит (0x80) установлен — это цифровой код DCS
            if ((t0 & 0x80) != 0)
            {
                int code = ((t0 & 0x07) * 100) + (((t1 >> 4) & 0x07) * 10) + (t1 & 0x07);
                return (code >= 23 && code <= 754)
                    ? string.Format("D{0:000}{1}", code, (t0 & 0x40) != 0 ? "I" : "N")
                    : string.Empty;
            }

            // Иначе это аналоговый субтон CTCSS в десятых долях Герца (например, 0x08 0x85 -> 88.5 Гц)
            string hex = string.Format("{0:X2}{1:X2}", t0, t1);
            return (int.TryParse(hex, out int tenths) && tenths >= 670 && tenths <= 2541)
                ? (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture)
                : string.Empty;
        }

        /// <summary>
        /// Преобразует 4-байтовый идентификатор прошивки ICOM в человекочитаемое название модели.
        /// </summary>
        private string MapModelName(string hex)
        {
            switch (hex)
            {
                case "22 51 02 00": return "IC-F3GS";
                case "22 51 02 01": return "IC-F3GS-2";
                case "22 51 01 00": return "IC-F3GT";
                case "22 51 01 01": return "IC-F3GT-2";
                case "22 52 02 00": return "IC-F4GS";
                case "22 52 01 00": return "IC-F4GT";
                default: return "IC-F3G (" + hex + ")";
            }
        }
    }
}
