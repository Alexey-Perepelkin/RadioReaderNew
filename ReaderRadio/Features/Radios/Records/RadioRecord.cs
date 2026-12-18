using System;
using System.Collections.Generic;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Основная учетная карточка радиостанции (центральная таблица БД).
    /// </summary>
    public class RadioRecord
    {
        /// <summary>
        /// Уникальный идентификатор записи в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Заводской серийный номер (уникальный идентификатор устройства).
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// Бухгалтерский инвентарный номер (Пример: 044244/8517/8727  или 580000038613/0000/2365).
        /// </summary>
        public string InventoryNumber { get; set; }

        /// <summary>
        /// Бухгалтерский сетевой номер (Приме: 23655800000386130000).
        /// </summary>
        public string NetworkNumber { get; set; }

        /// <summary>
        /// Наименование радиостанции по бухгалтерским основным средствам (ОС).
        /// </summary>
        public string OsName { get; set; }

        /// <summary>
        /// Внешний ключ на модель радиостанции (RadioModel.Id).
        /// </summary>
        public int RadioModelId { get; set; }

        /// <summary>
        /// Внешний ключ на подразделение-владельца (Owner.Id). Может быть null, если рация в общем резерве.
        /// </summary>
        public int? OwnerId { get; set; }

        /// <summary>
        /// Текущий статус радиостанции (в эксплуатации, на складе, в ремонте, списана).
        /// </summary>
        public RadioStatus Status { get; set; }

        /// <summary>
        /// Актуальный список прошитых каналов (в БД сохраняется как JSON-строка).
        /// </summary>
        public List<RadioChannel> Channels { get; set; }

        /// <summary>
        /// Дата последнего считывания конфигурации (частот) с устройства.
        /// </summary>
        public DateTime? LastReadDate { get; set; }

        /// <summary>
        /// Дата последнего технического обслуживания (ТО) и замеров параметров.
        /// </summary>
        public DateTime? LastMaintenanceDate { get; set; }

        /// <summary>
        /// Примечание по устройству.
        /// </summary>
        public string Comment { get; set; }

        public RadioRecord()
        {
            SerialNumber = string.Empty;
            InventoryNumber = string.Empty;
            NetworkNumber = string.Empty;
            OsName = string.Empty;
            Status = RadioStatus.InStock;
            Channels = new List<RadioChannel>();
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return $"S/N: {SerialNumber} (Инв.: {InventoryNumber})";
        }
    }
}
