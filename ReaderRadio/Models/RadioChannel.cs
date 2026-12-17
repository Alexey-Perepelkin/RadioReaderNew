using System;
using System.Globalization;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Описание одного прошитого канала радиостанции (хранится в JSON внутри RadioRecord).
    /// </summary>
    public class RadioChannel
    {
        /// <summary>
        /// Номер канала или зоны/канала (например: "1" или "Зона 1 - Кан. 4").
        /// </summary>
        public string ChannelNumber { get; set; }

        /// <summary>
        /// Имя канала, отображаемое на дисплее рации (если есть).
        /// </summary>
        public string ChannelName { get; set; }

        /// <summary>
        /// Частота приема (RX) в МГц (например: 151.825).
        /// </summary>
        public double RxFrequency { get; set; }

        /// <summary>
        /// Частота передачи (TX) в МГц (например: 151.825).
        /// </summary>
        public double TxFrequency { get; set; }

        /// <summary>
        /// Субтон или код шумоподавителя (CTCSS / DCS / Color Code), если используется.
        /// </summary>
        public string SquelchCode { get; set; }

        public RadioChannel()
        {
            ChannelNumber = string.Empty;
            ChannelName = string.Empty;
            SquelchCode = string.Empty;
        }

        /// <summary>
        /// Единый формат вывода канала для всех типов радиостанций:
        /// Номер | TX: ХХХ.ХХХ (PL) | RX: ХХХ.ХХХ (PL)
        /// </summary>
        public string ToDisplayString()
        {
            // Строгий формат ХХХ.ХХХ (3 цифры до точки, 3 после, разделитель — точка)
            string txStr = TxFrequency.ToString("000.000", CultureInfo.InvariantCulture);
            string rxStr = RxFrequency.ToString("000.000", CultureInfo.InvariantCulture);

            ParseSquelchTones(SquelchCode, out string txPl, out string rxPl);

            string txPart = string.IsNullOrEmpty(txPl) ? $"TX: {txStr}" : $"TX: {txStr} ({txPl})";
            string rxPart = string.IsNullOrEmpty(rxPl) ? $"RX: {rxStr}" : $"RX: {rxStr} ({rxPl})";

            return $"{ChannelNumber,2} | {txPart} | {rxPart}";
        }

        /// <summary>
        /// Разбирает строку SquelchCode (например: "88.5", "TX:88.5 RX:100.0", "TX:88.5")
        /// на отдельные тоны для TX и RX.
        /// </summary>
        private static void ParseSquelchTones(string squelch, out string txPl, out string rxPl)
        {
            txPl = string.Empty;
            rxPl = string.Empty;

            if (string.IsNullOrWhiteSpace(squelch))
                return;

            string s = squelch.Trim();

            // Если в строке явно разделены TX и RX (например, "TX:88.5 RX:100.0")
            if (s.Contains("TX:") || s.Contains("RX:"))
            {
                var parts = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var p in parts)
                {
                    if (p.StartsWith("TX:", StringComparison.OrdinalIgnoreCase))
                        txPl = p.Substring(3);
                    else if (p.StartsWith("RX:", StringComparison.OrdinalIgnoreCase))
                        rxPl = p.Substring(3);
                }
            }
            else
            {
                // Если записан один общий код (например, "88.5" или "D023N") — он действует и на TX, и на RX
                txPl = s;
                rxPl = s;
            }
        }

        public override string ToString() => ToDisplayString();
    }
}
