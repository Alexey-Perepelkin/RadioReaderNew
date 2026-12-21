using System;
using System.Collections.Generic;

namespace ReaderRadio.Import
{
    /// <summary>
    /// Метаданные редактируемого столбца целевой таблицы SQLite.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Описывает имя, русский заголовок, тип и связь со справочником для каждого столбца БД.
    /// • Откуда берёт данные: Заполняется в ExcelImporter.cs на основе PRAGMA table_info и [DisplayName].
    /// • Куда передаёт данные: Передаётся в консольное меню импорта для настройки сопоставления колонок.
    /// </remarks>
    public class TargetColumnInfo
    {
        public string Name { get; set; }
        public string DisplayTitle { get; set; }
        public string Type { get; set; }
        public bool IsNotNull { get; set; }
        public string ReferencedTable { get; set; }
    }

    /// <summary>
    /// Итоговая статистика выполненного импорта.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Собирает счётчики загруженных строк, пропущенных дублей и ненайденных ссылок.
    /// • Откуда берёт данные: Формируется в процессе работы метода ImportRows в ExcelImporter.cs.
    /// • Куда передаёт данные: Возвращается в ConsoleUI для вывода отчёта пользователю.
    /// </remarks>
    public class ImportSummary
    {
        public int ImportedCount { get; set; }
        public int SkippedDuplicatesCount { get; set; }
        public int SkippedMissingRefCount { get; set; }
        public HashSet<string> MissingReferences { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
}
