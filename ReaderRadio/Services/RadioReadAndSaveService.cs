using System;
using System.Collections.Generic;
using System.Linq;
using ReaderRadio.Data;
using ReaderRadio.Data.Repositories;
using ReaderRadio.Devices;
using ReaderRadio.Models;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Опрашивает выбранный COM-порт (Motorola GP / ICOM) или IP-адрес (MOTOTRBO)
    /// поддерживаемыми драйверами и автоматически сохраняет результат в базу данных SQLite.
    /// </summary>
    public class RadioReadAndSaveService
    {
        private readonly LookupRepository _lookupRepo;
        private readonly RadioRepository _radioRepo;
        private readonly FrequencyHistoryRepository _historyRepo;
        private readonly IEnumerable<IRadioReader> _readers;

        /// <summary>
        /// Единый конструктор: принимает контекст БД и список всех зарегистрированных драйверов (COM и IP).
        /// </summary>
        public RadioReadAndSaveService(DatabaseContext dbContext, IEnumerable<IRadioReader> readers)
        {
            if (dbContext == null) throw new ArgumentNullException(nameof(dbContext));
            if (readers == null) throw new ArgumentNullException(nameof(readers));

            _lookupRepo = new LookupRepository(dbContext);
            _radioRepo = new RadioRepository(dbContext);
            _historyRepo = new FrequencyHistoryRepository(dbContext);
            _readers = readers;
        }

        /// <summary>
        /// Читает радиостанцию с COM-порта (GP340, ICOM) и сохраняет в SQLite.
        /// Драйверы опрашиваются по очереди, пока один не ответит успешно.
        /// </summary>
        public ReadRadioResult ReadAndSave(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
                return ReadRadioResult.Fail("Не указан COM-порт.");

            foreach (var reader in _readers)
            {
                Console.WriteLine($"Проверка [{reader.ReaderName}] на {portName}...");
                var result = reader.Read(portName);

                if (result.IsSuccess)
                {
                    SaveToSqlite(result, reader);
                    return result;
                }
            }

            return ReadRadioResult.Fail($"На порту {portName} ни одна поддерживаемая радиостанция не ответила.");
        }

        /// <summary>
        /// Читает радиостанцию по IP-адресу (MOTOTRBO) и сохраняет в SQLite.
        /// </summary>
        public ReadRadioResult ReadAndSaveByIp(string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(ipAddress))
                return ReadRadioResult.Fail("Не указан IP-адрес.");

            foreach (var reader in _readers)
            {
                Console.WriteLine($"Проверка [{reader.ReaderName}] на {ipAddress}...");
                var result = reader.Read(ipAddress);

                if (result.IsSuccess)
                {
                    SaveToSqlite(result, reader);
                    return result;
                }

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Драйвер [{reader.ReaderName}] не ответил: {result.ErrorMessage}");
                Console.ResetColor();
            }

            return ReadRadioResult.Fail($"На {ipAddress} ни одна сетевая радиостанция не ответила.");
        }

        /// <summary>
        /// Сохраняет результат чтения в SQLite: справочник моделей, карточка рации, история частот.
        /// </summary>
        private void SaveToSqlite(ReadRadioResult result, IRadioReader reader)
        {
            string manufacturer = reader.Manufacturer;

            // Ищем модель в справочнике или добавляем автоматически при первом встреченном типе
            var models = _lookupRepo.GetRadioModels();
            var model = models.FirstOrDefault(m =>
                m.Name.Equals(result.ModelName, StringComparison.OrdinalIgnoreCase));

            int modelId = model != null
                ? model.Id
                : _lookupRepo.AddRadioModel(new RadioModel
                {
                    Name = result.ModelName,
                    Manufacturer = manufacturer,
                    DeviceType = "Носимая"
                });

            // Ищем рацию по серийному номеру, чтобы не затереть уже заполненные поля
            var radio = _radioRepo.GetBySerialNumber(result.SerialNumber);
            if (radio == null)
            {
                radio = new RadioRecord
                {
                    SerialNumber = result.SerialNumber,
                    RadioModelId = modelId,
                    Status = RadioStatus.InStock
                };
            }

            radio.Channels = result.Channels;
            radio.LastReadDate = DateTime.Now;

            int radioId = _radioRepo.SaveOrUpdate(radio);
            _historyRepo.Add(radioId, result.Channels, $"Считано ({reader.ReaderName})");

            Console.WriteLine($"Сохранено в SQLite (ID карточки: {radioId}, Производитель: {manufacturer}).");
        }
    }
}
