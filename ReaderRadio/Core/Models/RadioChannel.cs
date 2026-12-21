using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Текущая таблица запрограммированных каналов конкретной радиостанции.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит частоты приёма/передачи и субтоны по каждому каналу рации.
    /// • Откуда берёт данные: Из драйверов считывания раций (IRadioReader) и таблицы RadioChannels в SQLite.
    /// • Куда передаёт данные: Передаётся в Database.cs, журнал истории частот и Excel API.
    /// </remarks>
    [Table("RadioChannels")]
    public class RadioChannel
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID рации")]
        public int RadioId { get; set; }

        [DisplayName("Номер канала")]
        public int ChannelNumber { get; set; }

        [DisplayName("Имя канала")]
        public string ChannelName { get; set; } = string.Empty;

        [DisplayName("Частота RX МГц")]
        public string RxFrequency { get; set; } = string.Empty;

        [DisplayName("Частота TX МГц")]
        public string TxFrequency { get; set; } = string.Empty;

        [DisplayName("Тон RX")]
        public string RxTone { get; set; } = string.Empty;

        [DisplayName("Тон TX")]
        public string TxTone { get; set; } = string.Empty;
    }
}
