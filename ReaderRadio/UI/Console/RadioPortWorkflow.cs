using System;
using System.Collections.Generic;
using System.Linq;
using ReaderRadio.Devices;
using ReaderRadio.Services;
using ReaderRadio.UI.Console.Interfaces;
using ReaderRadio.Utils;

namespace ReaderRadio.UI.Console
{
    public class RadioPortWorkflow : IConsoleMenuModule
    {
        private readonly RadioReadAndSaveService _readService;
        private readonly List<ISerialNumberWriter> _serialWriters;
        private readonly LocalizationService _loc;

        public char HotKey => '1';
        public string Title => _loc.T("PortModuleTitle");

        public RadioPortWorkflow(RadioReadAndSaveService readService, IEnumerable<IRadioReader> readers, LocalizationService loc)
        {
            _readService = readService ?? throw new ArgumentNullException(nameof(readService));
            _serialWriters = readers?.OfType<ISerialNumberWriter>().ToList() ?? new List<ISerialNumberWriter>();
            _loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public void Run()
        {
            while (true)
            {
                PrintHeader();
                ConnectionEndpoint selected = SelectEndpoint();
                if (selected == null) return;

                System.Console.WriteLine($"\n{_loc.T("InterfaceLabel")} {selected.DisplayTitle}");
                System.Console.WriteLine($"{_loc.T("ReadingRadio")}\n");

                var result = _readService.ReadAndSave(selected.Target);
                PrintStandardResult(result);

                bool canWriteSerial = result != null && result.IsSuccess && !selected.IsNetwork && _serialWriters.Count > 0;
                if (canWriteSerial && string.Equals(result.SerialNumber, "Unknown", StringComparison.OrdinalIgnoreCase))
                    System.Console.WriteLine($"\n{_loc.T("UnknownSerialWarn")}");

                System.Console.WriteLine(canWriteSerial
                    ? $"\n{_loc.T("ActionsWithSerial")}"
                    : $"\n{_loc.T("ActionsNoSerial")}");

                while (true)
                {
                    var keyInfo = System.Console.ReadKey(intercept: true);
                    if (keyInfo.Key == ConsoleKey.Escape) return;
                    if (keyInfo.Key == ConsoleKey.Enter) break;

                    char upper = char.ToUpperInvariant(keyInfo.KeyChar);
                    if (canWriteSerial && (upper == 'S' || upper == 'Ы'))
                    {
                        HandleWriteSerialFlow(selected.Target, _serialWriters.First());
                        System.Console.WriteLine($"\n{_loc.T("ActionsNoSerial")}");
                    }
                }
            }
        }

        private void HandleWriteSerialFlow(string portName, ISerialNumberWriter writer)
        {
            System.Console.Write($"\n{_loc.T("EnterNewSerial")}");
            string newSerial = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(newSerial))
            {
                System.Console.WriteLine(_loc.T("WriteCancelled"));
                return;
            }

            System.Console.WriteLine(_loc.T("WritingSerial", newSerial, portName));
            if (writer.WriteSerialNumber(portName, newSerial, out string error))
            {
                System.Console.WriteLine(_loc.T("WriteSuccess"));
                PrintStandardResult(_readService.ReadAndSave(portName));
            }
            else
            {
                System.Console.WriteLine(_loc.T("WriteError", error));
            }
        }

        private ConnectionEndpoint SelectEndpoint()
        {
            while (true)
            {
                var endpoints = HardwareDiscoveryService.DiscoverActiveEndpoints();
                if (endpoints.Count == 0)
                {
                    System.Console.WriteLine($"\n{_loc.T("NoEndpoints")}");
                    System.Console.WriteLine(_loc.T("ConnectCable"));
                }
                else
                {
                    System.Console.WriteLine($"\n{_loc.T("AvailablePorts")}");
                    for (int i = 0; i < endpoints.Count; i++)
                        System.Console.WriteLine($"  [{i + 1}] {endpoints[i].DisplayTitle}");
                }

                System.Console.WriteLine($"  [R] {_loc.T("RefreshPorts")}");
                System.Console.WriteLine($"  [0] {_loc.T("BackToMain")}");

                while (true)
                {
                    var key = System.Console.ReadKey(intercept: true);
                    if (key.KeyChar == '0' || key.Key == ConsoleKey.Escape) return null;

                    char upper = char.ToUpperInvariant(key.KeyChar);
                    if (upper == 'R' || upper == 'К')
                    {
                        PrintHeader();
                        break;
                    }

                    if (char.IsDigit(key.KeyChar))
                    {
                        int index = (key.KeyChar - '0') - 1;
                        if (index >= 0 && index < endpoints.Count) return endpoints[index];
                    }
                }
            }
        }

        private void PrintStandardResult(ReadRadioResult result)
        {
            System.Console.WriteLine("\n------------------------------------------------------------");
            if (result != null && result.IsSuccess)
            {
                System.Console.WriteLine(_loc.T("StatusSuccess"));
                System.Console.WriteLine(_loc.T("ModelLabel", result.ModelName));
                System.Console.WriteLine(_loc.T("SerialLabel", result.SerialNumber));
                if (!string.IsNullOrWhiteSpace(result.NetworkId))
                    System.Console.WriteLine($"NETWORK ID:     {result.NetworkId}");
                System.Console.WriteLine(_loc.T("ChannelsLabel", result.Channels.Count));
                System.Console.WriteLine("------------------------------------------------------------");
                foreach (var ch in result.Channels)
                    System.Console.WriteLine($"  {ch.ToDisplayString()}");
            }
            else
            {
                System.Console.WriteLine(_loc.T("StatusError"));
                System.Console.WriteLine(_loc.T("ReasonLabel", result?.ErrorMessage ?? _loc.T("NoResponse")));
            }
            System.Console.WriteLine("------------------------------------------------------------");
        }

        private void PrintHeader()
        {
            System.Console.Clear();
            System.Console.WriteLine("============================================================");
            System.Console.WriteLine($"        {_loc.T("PortHeader")}");
            System.Console.WriteLine("============================================================");
        }
    }
}
