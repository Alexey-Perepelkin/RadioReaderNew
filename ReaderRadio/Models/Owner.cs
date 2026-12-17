using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Связующая сущность подразделения-владельца оборудования.
    /// Объединяет предприятие, отдел и станцию в единую точку привязки для раций и сотрудников.
    /// </summary>
    public class Owner
    {
        /// <summary>
        /// Уникальный идентификатор владельца в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на предприятие (Enterprise.Id). Обязательное поле.
        /// </summary>
        public int EnterpriseId { get; set; }

        /// <summary>
        /// Внешний ключ на отдел/участок (Department.Id). Может быть null, если рация числится за предприятием в целом.
        /// </summary>
        public int? DepartmentId { get; set; }

        /// <summary>
        /// Внешний ключ на станцию (Station.Id). Может быть null, если привязка к конкретной станции не требуется.
        /// </summary>
        public int? StationId { get; set; }

        /// <summary>
        /// Примечание (например: конкретный пост, парк или кабинет).
        /// </summary>
        public string Comment { get; set; }

        public Owner()
        {
            Comment = string.Empty;
        }
    }
}
