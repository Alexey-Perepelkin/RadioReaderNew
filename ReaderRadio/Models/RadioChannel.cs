using System;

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

        public override string ToString()
        {
            return $"Кан.{ChannelNumber}: RX {RxFrequency:F4} / TX {TxFrequency:F4} МГц";
        }
    }
}
