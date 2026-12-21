using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Связующий класс "Владелец / Подразделение" (Предприятие + Отдел + Станция).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Объединяет предприятие, отдел и станцию в единого балансодержателя.
    /// • Откуда берёт данные: Из таблицы Owners базы данных SQLite.
    /// • Куда передаёт данные: Передаётся в карточки радиостанций (RadioRecord), сотрудников (Employee) и накладные (Invoice).
    /// </remarks>
    [Table("Owners")]
    public class Owner
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        [DisplayName("ID предприятия")]
        public int EnterpriseId { get; set; }

        [DisplayName("ID отдела")]
        public int? DepartmentId { get; set; }

        [DisplayName("ID станции")]
        public int? StationId { get; set; }

        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;
    }
}
