using System;
using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Основная учётная карточка экземпляра радиостанции.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит серийный и инвентарный номера, статус, владельца, дату последнего ТО и сетевой номер рации.
    /// • Откуда берёт данные: Из таблицы Radios в SQLite, драйверов считывания (Devices/) и импорта Excel.
    /// • Куда передаёт данные: Передаётся во все модули программы (накладные, замеры ТО, ремонты, API для Excel).
    /// </remarks>
    [Table("Radios")]
    public class RadioRecord
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("Серийный номер")]
        public string SerialNumber { get; set; } = string.Empty;

        [DisplayName("Инвентарный номер")]
        public string InventoryNumber { get; set; } = string.Empty;

        [DisplayName("ID модели")]
        public int? RadioModelId { get; set; }

        [DisplayName("Модель текстом")]
        public string ModelText { get; set; } = string.Empty;

        [DisplayName("ID владельца")]
        public int? OwnerId { get; set; }

        [DisplayName("ID сотрудника")]
        public int? EmployeeId { get; set; }

        [DisplayName("Статус")]
        public RadioStatus Status { get; set; } = RadioStatus.InStock;

        [DisplayName("Сетевой номер")]
        public string NetworkNumber { get; set; } = string.Empty;

        [DisplayName("Дата последнего ТО")]
        public DateTime? LastMaintenanceDate { get; set; }

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString() => $"S/N: {SerialNumber} ({ModelText})";
    }
}
