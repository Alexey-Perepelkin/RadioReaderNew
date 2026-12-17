using System;
using System.Data.SQLite;
using System.Globalization;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>
    /// Базовый класс для всех репозиториев с общими методами работы с БД.
    /// </summary>
    public abstract class BaseRepository
    {
        protected readonly DatabaseContext Context;

        protected BaseRepository(DatabaseContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected DateTime? ParseDate(object value)
        {
            string str = value?.ToString();
            if (string.IsNullOrWhiteSpace(str)) return null;

            return DateTime.TryParse(str, null, DateTimeStyles.RoundtripKind, out DateTime dt)
                ? dt
                : (DateTime?)null;
        }

        protected string ToDbDate(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString("o") : null;
        }
    }
}
