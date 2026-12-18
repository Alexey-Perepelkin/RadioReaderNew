using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник моделей радиостанций (в Access: таблица radio_name).
    /// Используется для привязки конкретных устройств, норм параметров и запчастей.
    /// </summary>
    public class RadioModel
    {
        /// <summary>
        /// Уникальный идентификатор модели в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Наименование модели радиостанции (например: "Motorola DP4400", "РН-311М").
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Производитель оборудования (опционально, для удобной фильтрации и отчетов).
        /// </summary>
        public string Manufacturer { get; set; }

        /// <summary>
        /// Тип исполнения: носимая (портативная), возимая (локомотивная) или стационарная.
        /// </summary>
        public string DeviceType { get; set; }

        /// <summary>
        /// Рабочий диапазон частот модели (например: "VHF 136-174 МГц" или "2 МГц").
        /// </summary>
        public string FrequencyBand { get; set; }

        /// <summary>
        /// Примечание или технические особенности модели.
        /// </summary>
        public string Comment { get; set; }

        public RadioModel()
        {
            Name = string.Empty;
            Manufacturer = string.Empty;
            DeviceType = string.Empty;
            FrequencyBand = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Manufacturer)
                ? Name
                : $"{Manufacturer} {Name}";
        }
    }
}
