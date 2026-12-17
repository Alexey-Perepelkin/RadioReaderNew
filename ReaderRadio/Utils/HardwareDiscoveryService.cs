using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Описание найденного физического или сетевого подключения для опроса радиостанции.
    /// </summary>
    public class ConnectionEndpoint
    {
        public string Target { get; set; }       // Например: "COM4" или "192.168.10.1"
        public string DisplayTitle { get; set; } // Например: "USB-SERIAL CH340 (COM4)"
        public bool IsNetwork { get; set; }
    }

    /// <summary>
    /// Сканер подключенного оборудования в Windows (COM-адаптеры и сетевые интерфейсы MOTOTRBO RNDIS).
    /// </summary>
    public static class HardwareDiscoveryService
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

                        int open = fullName.LastIndexOf("(COM", StringComparison.OrdinalIgnoreCase);
                        int close = open >= 0 ? fullName.IndexOf(')', open) : -1;

                        if (open >= 0 && close > open)
                        {
                            string portName = fullName.Substring(open + 1, close - open - 1).Trim();
                            descriptions[portName] = fullName.Trim();
                        }
                    }
                }
            }
            catch
            {
                // Резервный режим, если WMI недоступен
            }

            return SerialPort.GetPortNames()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p.Length)
                .ThenBy(p => p)
                .Select(p => new ConnectionEndpoint
                {
                    Target = p,
                    DisplayTitle = descriptions.TryGetValue(p, out string title) ? title : p,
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
    }
}
