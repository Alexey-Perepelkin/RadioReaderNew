using System;
using System.Linq;
using ReaderRadio.Core;
using ReaderRadio.Devices;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Назначение: Поиск модели радиостанции в справочнике RadioModels по заводскому коду (ModelCode) или названию, либо её автосоздание.
    /// Откуда берёт данные: Принимает название/код модели от драйвера IRadioReader и список моделей из Core.Database.
    /// Куда передаёт данные: Возвращает найденную или созданную запись RadioModel в RadioReadAndSaveService.
    /// </summary>
    internal sealed class RadioModelResolver
    {
        private readonly Database _db;

        public RadioModelResolver(Database db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public RadioModel ResolveOrCreate(string rawModelName, IRadioReader reader)
        {
            string cleanName = string.IsNullOrWhiteSpace(rawModelName)
                ? "Неизвестная модель"
                : rawModelName.Trim();

            var existing = _db.GetAll<RadioModel>().FirstOrDefault(m =>
                cleanName.Equals(m.ModelCode, StringComparison.OrdinalIgnoreCase) ||
                cleanName.Equals(m.ModelName, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
                return existing;

            var created = new RadioModel
            {
                ModelName = cleanName,
                ModelCode = cleanName,
                Comment = $"Авто ({reader?.Manufacturer ?? "Неизвестно"})"
            };
            created.Id = _db.Insert(created);
            return created;
        }
    }
}
