using System;
using System.Collections.Generic;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.Test
{
    /// <summary>
    /// Тестовый (виртуальный) драйвер радиостанции для отладки без подключения физического оборудования.
    /// </summary>
    public class TestRadioReader : IRadioReader
    {
        public string Manufacturer => "Motorola (Test)";
        public string ReaderName => "Тестовая радиостанция (Mock)";

        /// <summary>
        /// Возвращает готовый набор тестовых данных радиостанции (модель, серийник и 4 канала с частотами и субтонами).
        /// </summary>
        public ReadRadioResult Read(string portName)
        {
            // Принимаем любой порт (или только "TEST", если захочешь ограничить)
            var channels = new List<RadioChannel>
            {
                new RadioChannel
                {
                    ChannelNumber = "1",
                    ChannelName = "Дежурный 1",
                    RxFrequency = 148.0250,
                    TxFrequency = 148.0250,
                    SquelchCode = "88.5"
                },
                new RadioChannel
                {
                    ChannelNumber = "2",
                    ChannelName = "Оперативный 2",
                    RxFrequency = 151.8250,
                    TxFrequency = 151.8250,
                    SquelchCode = "114.8"
                },
                new RadioChannel
                {
                    ChannelNumber = "3",
                    ChannelName = "Репитер 3",
                    RxFrequency = 164.5500,
                    TxFrequency = 159.9500,
                    SquelchCode = "D023N"
                },
                new RadioChannel
                {
                    ChannelNumber = "4",
                    ChannelName = "Резерв 4",
                    RxFrequency = 433.0750,
                    TxFrequency = 433.0750,
                    SquelchCode = ""
                }
            };

            return new ReadRadioResult
            {
                IsSuccess = true,
                ModelName = "DP2400e (TEST)",
                SerialNumber = "804TST0123",
                Channels = channels
            };
        }
    }
}
