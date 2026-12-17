using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Запускает локальный скрипт read_DP.ps1 из текущей директории приложения,
    /// используя библиотеки из соседней подпапки MototrboLibs.
    /// </summary>
    internal sealed class MototrboPortProtocol
    {
        private readonly string _ipAddress;

        public MototrboPortProtocol(string ipAddress)
        {
            _ipAddress = ipAddress;
        }

        public (string Model, string Serial, List<RadioChannel> Channels) ReadCodeplug()
        {
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            string scriptPath = Path.Combine(currentDir, "read_DP.ps1");
            string libsDir = Path.Combine(currentDir, "MototrboLibs");

            if (!File.Exists(scriptPath))
                throw new FileNotFoundException($"В текущей папке приложения не найден скрипт: {scriptPath}");

            if (!Directory.Exists(libsDir))
                throw new DirectoryNotFoundException($"В текущей папке приложения не найдена папка библиотек: {libsDir}");

            string ps32Path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"SysWOW64\WindowsPowerShell\v1.0\powershell.exe");

            if (!File.Exists(ps32Path))
                ps32Path = "powershell.exe";

            var psi = new ProcessStartInfo
            {
                FileName = ps32Path,
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"",
                WorkingDirectory = libsDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            psi.EnvironmentVariables["MOTOTRBO_LIBS"] = libsDir;
            psi.EnvironmentVariables["MOTOTRBO_IP"] = _ipAddress;

            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit(45000);

                if (proc.ExitCode != 0)
                    throw new Exception($"Ошибка скрипта read_DP.ps1 (код {proc.ExitCode}): {CleanClixml(stderr)} {stdout}".Trim());

                return ParseOutput(stdout);
            }
        }

        private static (string Model, string Serial, List<RadioChannel> Channels) ParseOutput(string rawOutput)
        {
            if (string.IsNullOrWhiteSpace(rawOutput))
                throw new InvalidDataException("Скрипт read_DP.ps1 не вернул данных.");

            string model = "MOTOTRBO";
            string serial = "Unknown";
            var channels = new List<RadioChannel>();

            string[] lines = rawOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();

                if (line.StartsWith("Model:", StringComparison.OrdinalIgnoreCase))
                {
                    model = line.Substring("Model:".Length).Trim();
                }
                else if (line.StartsWith("Serial:", StringComparison.OrdinalIgnoreCase))
                {
                    serial = line.Substring("Serial:".Length).Trim();
                }
                else if (line.Contains("|"))
                {
                    // Формат строки канала: 1|137,77500| 137,77500 (Номер|TX|RX)
                    string[] parts = line.Split('|');
                    if (parts.Length >= 3)
                    {
                        string chNum = parts[0].Trim();
                        string txStr = parts[1].Trim().Replace(',', '.');
                        string rxStr = parts[2].Trim().Replace(',', '.');

                        if (double.TryParse(txStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double tx) &&
                            double.TryParse(rxStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double rx))
                        {
                            string chName = (parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3]))
                                ? parts[3].Trim()
                                : $"Канал {chNum}";

                            channels.Add(new RadioChannel
                            {
                                ChannelNumber = chNum,
                                ChannelName = chName,
                                TxFrequency = Math.Round(tx, 5),
                                RxFrequency = Math.Round(rx, 5)
                            });
                        }
                    }
                }
            }

            if (serial == "Unknown" && channels.Count == 0)
                throw new FormatException($"Не удалось распознать данные в выводе read_DP.ps1:\n{rawOutput.Trim()}");

            return (model, serial, channels);
        }

        private static string CleanClixml(string stderr)
        {
            if (string.IsNullOrWhiteSpace(stderr)) return string.Empty;
            if (stderr.StartsWith("#< CLIXML"))
                return "Ошибка выполнения PowerShell (проверьте наличие DLL в папке MototrboLibs).";
            return stderr.Trim();
        }
    }
}
