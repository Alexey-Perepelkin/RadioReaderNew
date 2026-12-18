using System;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Справочник сотрудников (материально ответственных лиц и представителей подразделений).
    /// </summary>
    public class Employee
    {
        /// <summary>
        /// Уникальный идентификатор сотрудника в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Фамилия, имя и отчество сотрудника.
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// Номер служебного удостоверения (для сверки при приемке/выдаче оборудования).
        /// </summary>
        public string BadgeNumber { get; set; }

        /// <summary>
        /// Внешний ключ на должность (Position.Id). Может быть null, если должность не указана.
        /// </summary>
        public int? PositionId { get; set; }

        /// <summary>
        /// Внешний ключ на подразделение-владельца (Owner.Id), к которому приписан сотрудник.
        /// </summary>
        public int? OwnerId { get; set; }

        /// <summary>
        /// Сотовый телефон для оперативной связи.
        /// </summary>
        public string MobilePhone { get; set; }

        /// <summary>
        /// Ведомственный телефон (телефон РЖД).
        /// </summary>
        public string RailwayPhone { get; set; }

        /// <summary>
        /// Примечание.
        /// </summary>
        public string Comment { get; set; }

        public Employee()
        {
            FullName = string.Empty;
            BadgeNumber = string.Empty;
            MobilePhone = string.Empty;
            RailwayPhone = string.Empty;
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(BadgeNumber)
                ? FullName
                : $"{FullName} (уд. {BadgeNumber})";
        }
    }
}
