namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Модель найденного физического (COM) или сетевого (USB-IP) подключения для опроса радиостанции.
    /// Откуда берёт данные: Заполняется сканером ComPortFinder из системных COM-портов, WMI и сетевых интерфейсов RNDIS.
    /// Куда передаёт данные: Передаётся в консоль (UI\Console), будущие формы (UI\Forms) и ExcelApiServer для отображения и выбора порта.
    /// </summary>
    public class ConnectionEndpoint
    {
        /// <summary>Адрес подключения: имя COM-порта ("COM4") или IP-адрес ("192.168.10.1").</summary>
        public string Target { get; set; }

        /// <summary>Человекочитаемое название устройства (например: "USB-SERIAL CH340 (COM4)").</summary>
        public string DisplayTitle { get; set; }

        /// <summary>Признак сетевого подключения (true для MOTOTRBO USB-IP, false для COM-порта).</summary>
        public bool IsNetwork { get; set; }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(DisplayTitle) ? Target : DisplayTitle;
        }
    }
}
