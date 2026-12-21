using System;
using System.Net;
using System.Net.Sockets;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Драйвер считывания радиостанций Motorola MOTOTRBO (DP1400, DP2400e и др.) по USB-IP (RNDIS).
    /// Координирует работу протокола MototrboPortProtocol и парсера MototrboOutputParser.
    /// </summary>
    public class MototrboReader : IRadioReader
    {
        public string Manufacturer => "Motorola";
        public string ReaderName => "Motorola DP";

        public ReadRadioResult Read(string connectionTarget)
        {
            // Защита: если выбран COM-порт (для аналоговых раций), сетевой драйвер сразу пропускает его
            if (string.IsNullOrWhiteSpace(connectionTarget) ||
                !IPAddress.TryParse(connectionTarget.Trim(), out IPAddress ip) ||
                ip.AddressFamily != AddressFamily.InterNetwork)
            {
                return ReadRadioResult.Fail("Поддерживаются только сетевые IPv4-адреса USB-IP (например, 192.168.10.1).");
            }

            try
            {
                var protocol = new MototrboPortProtocol(ip.ToString());
                var (model, serial, channels) = protocol.ReadCodeplug();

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
