using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Парсер выходных данных внешнего моста read_DP.ps1 для радиостанций Motorola MOTOTRBO.
    /// </summary>
    internal static class MototrboOutputParser
    {
        public static (string Model, string Serial, List<RadioChannel> Channels) Parse(string rawOutput)
        {
            if (string.IsNullOrWhiteSpace(rawOutput))
                throw new InvalidDataException("Скрипт read_DP.ps1 не вернул данных.");

            string model = "MOTOTRBO";
            string serial = "Unknown";
            var channels = new List<RadioChannel>();

            string[] lines = rawOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line))
                    continue;

                if (line.StartsWith("Model:", StringComparison.OrdinalIgnoreCase))
                {
                    model = line.Substring("Model:".Length).Trim();
                }
                else if (line.StartsWith("Serial:", StringComparison.OrdinalIgnoreCase))
                {
                    serial = line.Substring("Serial:".Length).Trim();
                }
                else if (line.Contains("|"))
                {
                    // Формат строки от read_DP.ps1: Номер | TX | RX | Имя | Тон
                    string[] parts = line.Split('|');
                    if (parts.Length >= 3)
                    {
                        string chNum = parts[0].Trim();
                        string txStr = parts[1].Trim().Replace(',', '.');
                        string rxStr = parts[2].Trim().Replace(',', '.');

                        if (double.TryParse(txStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double tx) &&
                            double.TryParse(rxStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double rx))
                        {
                            string chName = (parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3]))
                                ? parts[3].Trim()
                                : $"Канал {chNum}";

                            string rawTone = (parts.Length >= 5 && !string.IsNullOrWhiteSpace(parts[4]))
                                ? parts[4].Trim()
                                : string.Empty;

                            channels.Add(new RadioChannel
                            {
                                ChannelNumber = chNum,
                                ChannelName = chName,
                                TxFrequency = Math.Round(tx, 5),
                                RxFrequency = Math.Round(rx, 5),
                                SquelchCode = NormalizeMototrboTone(rawTone)
                            });
                        }
                    }
                }
            }

            if (serial == "Unknown" && channels.Count == 0)
                throw new FormatException($"Не удалось распознать данные в выводе read_DP.ps1:\n{rawOutput.Trim()}");

            return (model, serial, channels);
        }

        /// <summary>
        /// Приводит строку тона из read_DP.ps1 ("88.5" или "RX/TX") к единому формату модели RadioChannel.
        /// </summary>
        private static string NormalizeMototrboTone(string rawTone)
        {
            if (string.IsNullOrWhiteSpace(rawTone))
                return string.Empty;

            // В read_DP.ps1 разные тоны пишутся как "$rxTone/$txTone"
            if (rawTone.Contains("/"))
            {
                var pair = rawTone.Split('/');
                string rx = pair.Length > 0 ? pair[0].Trim() : string.Empty;
                string tx = pair.Length > 1 ? pair[1].Trim() : string.Empty;

                if (!string.IsNullOrEmpty(tx) && !string.IsNullOrEmpty(rx))
                    return $"TX:{tx} RX:{rx}";
                if (!string.IsNullOrEmpty(tx))
                    return $"TX:{tx}";
                if (!string.IsNullOrEmpty(rx))
                    return $"RX:{rx}";
            }

            return rawTone;
        }
    }
}
