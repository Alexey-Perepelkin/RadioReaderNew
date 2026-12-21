using System;
using System.Collections.Generic;
using ReaderRadio.Models;

namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Унифицированный контейнер результата считывания данных с радиостанции (по COM, IP или из тестового драйвера).
    /// Откуда берёт данные: Заполняется конкретными драйверами (MotorolaGpReader, MototrboReader, IcomF3GReader, ComradeR5Reader, TestRadioReader).
    /// Куда передаёт данные: Возвращается через контракт IRadioReader в RadioReadAndSaveService, UI (консоль/формы) и ExcelApiServer.
    /// </summary>
    public class ReadRadioResult
    {
        /// <summary>Успешно ли прошло чтение.</summary>
        public bool IsSuccess { get; set; }

        /// <summary>Текст ошибки (если IsSuccess == false).</summary>
        public string ErrorMessage { get; set; }

        /// <summary>Считанное название/код модели (например: "GP340", "DP2400e", "H02JDC9VA1AN").</summary>
        public string ModelName { get; set; }

        /// <summary>Заводской серийный номер устройства.</summary>
        public string SerialNumber { get; set; }

        /// <summary>Сетевой идентификатор (Radio ID / DMR ID), если поддерживается станцией.</summary>
        public string NetworkId { get; set; }

        /// <summary>Список считанных каналов (RX / TX / субтоны).</summary>
        public List<RadioChannel> Channels { get; set; }

        public ReadRadioResult()
        {
            ErrorMessage = string.Empty;
            ModelName = string.Empty;
            SerialNumber = string.Empty;
            NetworkId = string.Empty;
            Channels = new List<RadioChannel>();
        }

        public static ReadRadioResult Fail(string error) => new ReadRadioResult
        {
            IsSuccess = false,
            ErrorMessage = error
        };
    }
}
