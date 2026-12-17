using System;
using System.Collections.Generic;

namespace ReaderRadio.Models
{
    /// <summary>
    /// Запись в истории изменений частот (каналов) конкретной радиостанции.
    /// Позволяет отследить, какие частоты были прошиты в устройство на определенную дату.
    /// </summary>
    public class RadioFrequencyHistory
    {
        /// <summary>
        /// Уникальный идентификатор записи истории в базе данных (Primary Key).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Внешний ключ на радиостанцию (RadioRecord.Id).
        /// </summary>
        public int RadioId { get; set; }

        /// <summary>
        /// Дата и время фиксации данного списка частот.
        /// </summary>
        public DateTime RecordedDate { get; set; }

        /// <summary>
        /// Список каналов на момент фиксации (в БД сохраняется как JSON-строка).
        /// </summary>
        public List<RadioChannel> Channels { get; set; }

        /// <summary>
        /// Примечание или основание изменения (например: "Плановая перепрошивка", "Считано при приемке").
        /// </summary>
        public string Comment { get; set; }

        public RadioFrequencyHistory()
        {
            RecordedDate = DateTime.Now;
            Channels = new List<RadioChannel>();
            Comment = string.Empty;
        }

        public override string ToString()
        {
            return $"{RecordedDate:dd.MM.yyyy HH:mm} — каналов: {Channels?.Count ?? 0}";
        }
    }
}
