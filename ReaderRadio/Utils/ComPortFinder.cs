using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Описание найденного в системе COM-порта.
    /// </summary>
    public class ComPortInfo
    {
        /// <summary>Системное имя порта (например: "COM3").</summary>
        public string PortName { get; set; }

        /// <summary>Понятное описание устройства из Диспетчера устройств Windows.</summary>
        public string Description { get; set; }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Description)
                ? PortName
                : $"{PortName} — {Description}";
        }
    }

    /// <summary>
    /// Утилита поиска подключенных COM-портов и USB-программаторов в Windows.
    /// </summary>
    public static class ComPortFinder
    {
        /// <summary>
        /// Возвращает список всех доступных COM-портов с их описаниями из Диспетчера устройств.
        /// </summary>
        public static List<ComPortInfo> GetAvailablePorts()
        {
            var result = new Dictionary<string, ComPortInfo>(StringComparer.OrdinalIgnoreCase);

            // 1. Сначала получаем базовый список активных имен портов (COM1, COM3...)
            foreach (string port in SerialPort.GetPortNames())
            {
                string cleanPort = port.Trim();
                if (!result.ContainsKey(cleanPort))
                {
                    result[cleanPort] = new ComPortInfo
                    {
                        PortName = cleanPort,
                        Description = "Последовательный порт"
                    };
                }
            }

            // 2. Обогащаем список подробными названиями через WMI (чтобы видеть чип программатора: CH340, FTDI, Prolific)
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string fullName = obj["Name"]?.ToString();
                        if (string.IsNullOrWhiteSpace(fullName))
                            continue;

                        // Ищем последнее вхождение (COMx) в строке, например: "USB-SERIAL CH340 (COM4)"
                        var match = Regex.Match(fullName, @"\((COM\d+)\)", RegexOptions.IgnoreCase);
                        if (match.Success)
                        {
                            string portName = match.Groups[1].Value.ToUpper();
                            // Отрезаем "(COM4)" из конца, оставляя чистое название устройства
                            string desc = fullName.Replace(match.Value, "").Trim();

                            if (result.ContainsKey(portName))
                            {
                                result[portName].Description = desc;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Если служба WMI заблокирована политиками безопасности на рабочем ПК,
                // программа просто вернет базовый список портов без падения.
            }

            // Сортируем порты по числовому номеру (COM2 идет перед COM10)
            return result.Values
                .OrderBy(p => ExtractPortNumber(p.PortName))
                .ToList();
        }

        /// <summary>
        /// Пытается автоматически найти порт USB-программатора (исключая встроенный системный COM1).
        /// Если подключен ровно один USB-переходник — сразу возвращает его имя, иначе null.
        /// </summary>
        public static string FindSingleUsbProgrammerPort()
        {
            var usbPorts = GetAvailablePorts()
                .Where(p => !p.PortName.Equals("COM1", StringComparison.OrdinalIgnoreCase))
                .ToList();

            return usbPorts.Count == 1 ? usbPorts[0].PortName : null;
        }

        private static int ExtractPortNumber(string portName)
        {
            string digits = Regex.Replace(portName ?? "", @"\D", "");
            return int.TryParse(digits, out int num) ? num : 999;
        }
    }
}
