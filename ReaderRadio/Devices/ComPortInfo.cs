namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Модель данных с описанием найденного в системе порта подключения (COM-порт или IP-адрес).
    /// Откуда берёт данные: Заполняется утилитой ComPortFinder из системных интерфейсов и WMI.
    /// Куда передаёт данные: Передаётся в сервисы, консольное меню и будущие формы UI для отображения пользователю и выбора.
    /// </summary>
    public class ComPortInfo
    {
        /// <summary>Системное имя порта (например: "COM3").</summary>
        public string PortName { get; set; }

        /// <summary>Понятное описание устройства из Диспетчера устройств Windows.</summary>
        public string Description { get; set; }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Description)
                ? PortName
                : $"{PortName} — {Description}";
        }
    }
}
