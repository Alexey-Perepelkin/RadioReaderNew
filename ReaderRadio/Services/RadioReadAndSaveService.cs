using System;
using System.Collections.Generic;
using ReaderRadio.Core;
using ReaderRadio.Data;
using ReaderRadio.Devices;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Назначение: Единый координатор считывания радиостанций (COM/IP), сверки частот и сохранения данных в SQLite.
    /// Откуда берёт данные: Принимает порт/IP от консольного меню или ExcelApiServer, опрашивает драйверы IRadioReader и получает ReadRadioResult.
    /// Куда передаёт данные: Координирует работу RadioModelResolver, RadioStorageService и FrequencyCheckService.
    /// </summary>
    public class RadioReadAndSaveService
    {
        private readonly IEnumerable<IRadioReader> _readers;
        private readonly RadioModelResolver _modelResolver;
        private readonly RadioStorageService _storage;
        private readonly FrequencyCheckService _freqChecker;

        public RadioReadAndSaveService(DatabaseContext dbContext, IEnumerable<IRadioReader> readers)
            : this(new Database("Data\\ReaderRadio.sqlite"), readers)
        {
        }

        public RadioReadAndSaveService(Database db, IEnumerable<IRadioReader> readers)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            _readers = readers ?? throw new ArgumentNullException(nameof(readers));
            _modelResolver = new RadioModelResolver(db);
            _storage = new RadioStorageService(db);
            _freqChecker = new FrequencyCheckService(db);
        }

        public ReadRadioResult ReadAndSave(string portName) => ReadAndSaveInternal(portName, "COM-порт");
        public ReadRadioResult ReadAndSaveByIp(string ipAddress) => ReadAndSaveInternal(ipAddress, "IP-адрес");

        private ReadRadioResult ReadAndSaveInternal(string target, string targetLabel)
        {
            if (string.IsNullOrWhiteSpace(target))
                return ReadRadioResult.Fail($"Не указан {targetLabel}.");

            foreach (var reader in _readers)
            {
                Console.WriteLine($"Проверка [{reader.ReaderName}] на {target}...");
                var result = reader.Read(target);
                if (result.IsSuccess)
                {
                    SaveToSqlite(result, reader);
                    return result;
                }
            }

            return ReadRadioResult.Fail($"На {target} ни одна поддерживаемая радиостанция не ответила.");
        }

        public void SaveToSqlite(ReadRadioResult result, IRadioReader reader)
        {
            var model = _modelResolver.ResolveOrCreate(result.ModelName, reader);
            var radio = _storage.Save(result, model, reader);

            foreach (var warning in _freqChecker.Check(radio, result))
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[ВНИМАНИЕ] {warning}");
                Console.ResetColor();
            }

            Console.WriteLine($"Сохранено в SQLite (ID карточки: {radio.Id}, Модель: {model.ModelName}).");
        }
    }
}
