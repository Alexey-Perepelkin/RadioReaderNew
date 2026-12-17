using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Высокоуровневый драйвер считывания радиостанций Motorola MOTOTRBO (DP1400, DP2400e и др.)
    /// для интеграции в единую систему опроса ReaderRadio через интерфейс IRadioReader.
    /// </summary>
    public class MototrboReader : IRadioReader
    {
        /// <summary>
        /// Производитель оборудования (используется при сохранении в базу данных SQLite).
        /// </summary>
        public string Manufacturer => "Motorola";

        /// <summary>
        /// Отображаемое название драйвера в консоли/интерфейсе.
        /// </summary>
        public string ReaderName => "Motorola MOTOTRBO (USB-IP / XNL)";

        /// <summary>
        /// Сканирует сетевые интерфейсы Windows и ищет виртуальный USB-адаптер (RNDIS) радиостанции MOTOTRBO.
        /// При подключении по USB станция поднимает сеть 192.168.10.x, где ПК получает адрес .2, а сама рация — 192.168.10.1.
        /// </summary>
        /// <returns>IP-адрес радиостанции ("192.168.10.1") или null, если станция не подключена.</returns>
        public static string FindConnectedRadioIp()
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                // Пропускаем отключённые сетевые адаптеры
                if (ni.OperationalStatus != OperationalStatus.Up)
                    continue;

                foreach (UnicastIPAddressInformation addr in ni.GetIPProperties().UnicastAddresses)
                {
                    // Нас интересуют только IPv4-адреса
                    if (addr.Address.AddressFamily != AddressFamily.InterNetwork)
                        continue;

                    byte[] b = addr.Address.GetAddressBytes();

                    // Проверяем принадлежность к стандартной подсети MOTOTRBO USB-IP (192.168.10.x)
                    if (b[0] == 192 && b[1] == 168 && b[2] == 10 && b[3] != 1)
                        return "192.168.10.1";
                }
            }
            return null;
        }

        /// <summary>
        /// Основной метод интерфейса IRadioReader.
        /// Считывает модель, серийный номер и список каналов с подключённой радиостанции MOTOTRBO.
        /// </summary>
        /// <param name="connectionTarget">
        /// Явный IP-адрес (например, "192.168.10.1") либо имя COM-порта / пустая строка
        /// (в этом случае драйвер сам найдёт USB-IP интерфейс радиостанции).
        /// </param>
        public ReadRadioResult Read(string connectionTarget)
        {
            string targetIp = connectionTarget;

            // Если при автоматическом переборе передан COM-порт (от GP340/Icom) или пустая строка —
            // ищем подключённую по USB-кабелю станцию MOTOTRBO через сетевые адаптеры
            if (string.IsNullOrWhiteSpace(targetIp) || targetIp.StartsWith("COM", StringComparison.OrdinalIgnoreCase))
            {
                targetIp = FindConnectedRadioIp();
                if (string.IsNullOrEmpty(targetIp))
                    return ReadRadioResult.Fail("Радиостанция MOTOTRBO не обнаружена в сетевых подключениях (192.168.10.x).");
            }

            try
            {
                // Запускаем чтение по протоколу XNL/XCMP
                var protocol = new MototrboPortProtocol(targetIp.Trim());
                var (model, serial, channels) = protocol.ReadCodeplug();

                // Возвращаем унифицированный результат для вывода на экран и записи в SQLite
                return new ReadRadioResult
                {
                    IsSuccess = true,
                    ModelName = string.IsNullOrWhiteSpace(model) ? "MOTOTRBO" : model,
                    SerialNumber = string.IsNullOrWhiteSpace(serial) ? "Unknown" : serial,
                    Channels = channels
                };
            }
            catch (Exception ex)
            {
                return ReadRadioResult.Fail(ex.Message);
            }
        }
    }
}