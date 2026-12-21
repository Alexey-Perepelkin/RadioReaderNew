using System.Globalization;

namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Независимый контейнер параметров одного канала, считанного драйвером с радиостанции.
    /// Откуда берёт данные: Заполняется драйверами радиостанций (Motorola, ICOM, Comrade, Test) при разборе данных с порта.
    /// Куда передаёт данные: Передаётся в списке ReadRadioResult.Channels в координатор RadioReadAndSaveService, UI и ExcelApiServer.
    /// </summary>
    public class ReadChannelInfo
    {
        public string ChannelNumber { get; set; }
        public string ChannelName { get; set; }
        public double RxFrequency { get; set; }
        public double TxFrequency { get; set; }
        public string SquelchCode { get; set; }

        public string RxFrequencyText => RxFrequency > 0 ? RxFrequency.ToString("0.0000", CultureInfo.InvariantCulture) : string.Empty;
        public string TxFrequencyText => TxFrequency > 0 ? TxFrequency.ToString("0.0000", CultureInfo.InvariantCulture) : string.Empty;

        public string ToDisplayString()
        {
            string namePart = string.IsNullOrWhiteSpace(ChannelName) ? "" : $" ({ChannelName})";
            string tonePart = string.IsNullOrWhiteSpace(SquelchCode) ? "" : $" [тон: {SquelchCode}]";
            return $"Кан. {ChannelNumber}{namePart}: RX {RxFrequencyText} / TX {TxFrequencyText}{tonePart}";
        }
    }
}
