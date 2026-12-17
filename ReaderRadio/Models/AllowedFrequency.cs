using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник разрешенных частот для конкретного предприятия.
    /// Используется для автоматической проверки прошитых каналов при приемке и обслуживании.
    /// </summary>
    public class AllowedFrequency
    {
        /// <summary>
        /// Уникальный идентификатор записи в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на предприятие (Enterprise.Id), которому разрешена данная частота.
        /// </summary>
        public int EnterpriseId { get; set; }

        /// <summary>
        /// Номинал частоты в МГц (например: 151.825).
        /// </summary>
        public double Frequency { get; set; }

        /// <summary>
        /// Наименование или назначение канала (например: "Поездная радиосвязь", "Маневровый 1 район").
        /// </summary>
        public string ChannelPurpose { get; set; }

        /// <summary>
        /// Номер разрешения / частотного присвоения или примечание.
        /// </summary>
        public string PermitInfo { get; set; }

        public AllowedFrequency()
        {
            ChannelPurpose = string.Empty;
            PermitInfo = string.Empty;
        }

        public override string ToString()
        {
            return $"{Frequency:F4} МГц — {ChannelPurpose}";
        }
    }
}
