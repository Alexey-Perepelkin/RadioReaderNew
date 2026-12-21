using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Единый сканер подключенного оборудования в Windows (COM-адаптеры и сетевые интерфейсы MOTOTRBO RNDIS).
    /// Откуда берёт данные: Из SerialPort.GetPortNames(), WMI (Win32_PnPEntity) и сетевых адаптеров Windows (NetworkInterface).
    /// Куда передаёт данные: Возвращает список ConnectionEndpoint в сервисы, ExcelApiServer и слои интерфейса (UI\Console, UI\Forms).
    /// </summary>
    public static class ComPortFinder
    {
        /// <summary>
        /// Возвращает актуальный список всех доступных COM-портов и подключенных USB-IP радиостанций.
        /// </summary>
        public static List<ConnectionEndpoint> DiscoverActiveEndpoints()
        {
            var endpoints = new List<ConnectionEndpoint>();
            endpoints.AddRange(GetComEndpoints());
            endpoints.AddRange(GetMototrboNetworkEndpoints());
            return endpoints;
        }

        /// <summary>
        /// Пытается автоматически найти единственный подключенный USB-программатор или USB-IP станцию (исключая системный COM1).
        /// </summary>
        public static ConnectionEndpoint FindSingleActiveEndpoint()
        {
            var active = DiscoverActiveEndpoints()
                .Where(e => e.IsNetwork || !e.Target.Equals("COM1", StringComparison.OrdinalIgnoreCase))
                .ToList();

            return active.Count == 1 ? active[0] : null;
        }

        private static List<ConnectionEndpoint> GetComEndpoints()
        {
            var descriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string fullName = obj["Name"]?.ToString();
                        if (string.IsNullOrWhiteSpace(fullName)) continue;

                        var match = Regex.Match(fullName, @"\((COM\d+)\)", RegexOptions.IgnoreCase);
                        if (match.Success)
                        {
                            string portName = match.Groups[1].Value.ToUpper();
                            descriptions[portName] = fullName.Trim();
                        }
                    }
                }
            }
            catch
            {
                // Резервный режим, если служба WMI заблокирована политиками безопасности
            }

            return SerialPort.GetPortNames()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(ExtractPortNumber)
                .Select(p => new ConnectionEndpoint
                {
                    Target = p.Trim(),
                    DisplayTitle = descriptions.TryGetValue(p.Trim(), out string title) ? title : p.Trim(),
                    IsNetwork = false
                })
                .ToList();
        }

        private static List<ConnectionEndpoint> GetMototrboNetworkEndpoints()
        {
            var endpoints = new List<ConnectionEndpoint>();

            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;

                    string desc = ni.Description ?? string.Empty;
                    string name = ni.Name ?? string.Empty;

                    bool isRndis = desc.IndexOf("MOTOTRBO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   desc.IndexOf("Remote NDIS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("MOTOTRBO", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!isRndis) continue;

                    var ipProps = ni.GetIPProperties();
                    string radioIp = ipProps.GatewayAddresses
                        .Select(g => g.Address)
                        .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
                        ?.ToString();

                    if (string.IsNullOrEmpty(radioIp))
                    {
                        var unicast = ipProps.UnicastAddresses
                            .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);

                        if (unicast != null)
                        {
                            byte[] b = unicast.Address.GetAddressBytes();
                            radioIp = $"{b[0]}.{b[1]}.{b[2]}.1";
                        }
                    }

                    if (!string.IsNullOrEmpty(radioIp))
                    {
                        endpoints.Add(new ConnectionEndpoint
                        {
                            Target = radioIp,
                            DisplayTitle = $"Motorola MOTOTRBO USB-IP ({radioIp})",
                            IsNetwork = true
                        });
                    }
                }
            }
            catch
            {
                // Игнорируем временные ошибки опроса сетевых интерфейсов
            }

            return endpoints;
        }

        private static int ExtractPortNumber(string portName)
        {
            string digits = Regex.Replace(portName ?? "", @"\D", "");
            return int.TryParse(digits, out int num) ? num : 999;
        }
    }
}
