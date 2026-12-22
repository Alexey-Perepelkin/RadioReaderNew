using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;


namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Назначение: Протокол обмена с радиостанциями Motorola MOTOTRBO (DP) через запуск внешнего 32-битного скрипта read_DP.ps1.
    /// Откуда берёт данные: Принимает IP-адрес рации от MototrboReader, запускает PowerShell x86 со скриптом read_DP.ps1 и библиотеками из MototrboLibs.
    /// Куда передаёт данные: Передаёт сырой текстовый вывод скрипта в MototrboOutputParser и возвращает распарсенные данные (модель, S/N, каналы) в MototrboReader.
    /// </summary>
    internal sealed class MototrboPortProtocol
    {
        private readonly string _ipAddress;

        public MototrboPortProtocol(string ipAddress)
        {
            _ipAddress = ipAddress;
        }

        public (string Model, string Serial, List<ReadChannelInfo> Channels) ReadCodeplug()
        {
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            // Пути к файлам и библиотекам
            string moduleDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Devices", "MOTOROLA", "DP");
            string scriptPath = Path.Combine(moduleDir, "read_DP.ps1");
            string libsDir = Path.Combine(moduleDir, "MototrboLibs");

            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("Не найден скрипт read_DP.ps1.", scriptPath);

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

                return MototrboOutputParser.Parse(stdout);
            }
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
