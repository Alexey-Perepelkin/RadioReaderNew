using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Запускает локальный 32-битный скрипт read_DP.ps1 из текущей директории приложения,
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
                throw new FileNotFoundException($"В папке приложения не найден скрипт: {scriptPath}");

            if (!Directory.Exists(libsDir))
                throw new DirectoryNotFoundException($"В папке приложения не найдена папка библиотек: {libsDir}");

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
