namespace ReaderRadio.Devices
{
    /// <summary>
    /// Общий интерфейс драйвера считывания радиостанций.
    /// </summary>
    public interface IRadioReader
    {
        /// <summary>
        /// Понятное название типа считывателя (например: "Motorola GP (COM / SBEP)").
        /// </summary>
        string ReaderName { get; }
        string Manufacturer { get; } 

        /// <summary>
        /// Выполняет подключение к радиостанции по указанному порту или IP-адресу и считывает её данные.
        /// </summary>
        /// <param name="connectionTarget">Имя COM-порта (например: "COM3") или IP-адрес (например: "192.168.10.1").</param>
        ReadRadioResult Read(string connectionTarget);
    }
}
