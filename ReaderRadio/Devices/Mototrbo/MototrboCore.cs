using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Ядро чтения codeplug MOTOTRBO через XNL/XCMP (IP 8002).
    /// Логика 1:1 повторяет рабочий PowerShell-скрипт read_DP.ps1.
    /// Все DLL Motorola должны лежать в baseDir (рядом с exe).
    /// </summary>
    internal static class MototrboCore
    {
        public static string ReadRaw(string ipAddress, string baseDir)
        {
            Console.WriteLine("[MototrboCore] baseDir = " + baseDir);

            // Подписчик на разрешение зависимостей — ищем DLL в baseDir
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                string dllName = (args.Name.Split(',')[0]) + ".dll";
                string path = Path.Combine(baseDir, dllName);
                if (File.Exists(path))
                {
                    Console.WriteLine("[MototrboCore] AssemblyResolve -> " + path);
                    return Assembly.LoadFrom(path);
                }
                return null;
            };

            Console.WriteLine("[MototrboCore] Загрузка DLL...");
            Assembly pipeAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Common.Communication.CommunicationPipe.dll"));
            Assembly xnlAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Common.Communication.XNL.dll"));
            Assembly ifaceAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Common.Communication.CommonInterface.dll"));
            Assembly ishAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Common.Communication.IshHandler.dll"));
            Assembly seqAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Common.Communication.PcrSequenceManager.dll"));
            Assembly pbaAsm = Assembly.LoadFrom(Path.Combine(baseDir, "Pba.dll"));
            Console.WriteLine("[MototrboCore] DLL загружены.");

            object pipe = null;
            object xnl = null;

            try
            {
                Console.WriteLine("[MototrboCore] Создание TcpClientCommPipe...");
                IPAddress ip = IPAddress.Parse(ipAddress);
                Type tcpType = pipeAsm.GetType("Motorola.Common.Communication.CommunicationPipe.TcpClientCommPipe");
                pipe = Activator.CreateInstance(tcpType, new object[] { ip, 8002, 5000, true });
                Console.WriteLine("[MototrboCore] Pipe создан.");

                Console.WriteLine("[MototrboCore] Создание Xnl...");
                Type xnlType = xnlAsm.GetType("Motorola.Common.Communication.Xnl");
                xnl = Activator.CreateInstance(xnlType);

                Console.WriteLine("[MototrboCore] Вызов Connect...");
                xnlType.GetMethod("Connect").Invoke(xnl, new object[] { pipe });
                Console.WriteLine("[MototrboCore] Connect выполнен.");

                MethodInfo sendMethod = xnlType.GetMethod("SendDataMessage", new Type[] { typeof(byte[]), typeof(int) });
                MethodInfo recvMethod = xnlType.GetMethod("ReceiveDataMessage", new Type[] { typeof(int), typeof(ushort) });

                Console.WriteLine("[MototrboCore] Запрос модели...");
                ushort txM = (ushort)sendMethod.Invoke(xnl, new object[] { new byte[] { 0x00, 0x10, 0x00 }, 3 });
                byte[] respM = (byte[])recvMethod.Invoke(xnl, new object[] { 2000, txM });
                string model = (respM != null && respM.Length > 3)
                    ? Encoding.ASCII.GetString(respM, 3, respM.Length - 3).Trim('\0')
                    : "Not found";
                Console.WriteLine("[MototrboCore] Model = " + model);

                Console.WriteLine("[MototrboCore] Запрос серийного номера...");
                ushort txS = (ushort)sendMethod.Invoke(xnl, new object[] { new byte[] { 0x00, 0x11, 0x00 }, 3 });
                byte[] respS = (byte[])recvMethod.Invoke(xnl, new object[] { 2000, txS });
                string serial = (respS != null && respS.Length > 3)
                    ? Encoding.ASCII.GetString(respS, 3, respS.Length - 3).Trim('\0')
                    : "Not found";
                Console.WriteLine("[MototrboCore] Serial = " + serial);

                string helperCode = @"
using System;
using Motorola.Common.Communication;
using Motorola.Common.Communication.CommunicationPipe;
using Motorola.Common.Communication.IshHandler;
using Motorola.Common.Communication.SequenceManager;
using Motorola.Common.Communication.Pba;

public class XnlBridgeExecutor : IMessageExecutor {
    private Xnl _xnl;
    private int _timeout = 5000;
    public ICommunicationPipe CommPipe { get; set; }

    public XnlBridgeExecutor(Xnl xnl, ICommunicationPipe pipe) {
        _xnl = xnl;
        CommPipe = pipe;
    }
    public void Setup() { }
    public void TearDown() { }
    public void SetRxTimeoutTimer(int timeout) { _timeout = timeout; }
    public void SendAndReceiveMessage(IMessage msg) {
        byte[] buf = new byte[4096];
        int len = msg.BuildCommandMessage(buf);
        ushort tid = _xnl.SendDataMessage(buf, len);
        if (msg.hasReply) {
            int wait = msg.ReadTimeout > 0 ? msg.ReadTimeout : _timeout;
            byte[] resp = _xnl.ReceiveDataMessage(wait, tid);
            if (resp != null) {
                msg.DecodeReplyMessage(resp, 0, resp.Length);
            }
        }
    }
    public void Dispose() { }

    public static PbaObject ReadCodeplug(Xnl xnl, ICommunicationPipe pipe) {
        var exec = new XnlBridgeExecutor(xnl, pipe);
        int maxPkt = 1024;
        var ioCtrl = new IOController(exec, maxPkt, false);
        var ishHandler = new CommonIshHandler(exec, maxPkt);
        var seq = new PcrCpsSequenceManager(exec, maxPkt, ioCtrl, ishHandler);
        var pba = new PbaObject();
        return seq.ReadDevice(pba, 1);
    }
}";

                Console.WriteLine("[MototrboCore] Компиляция helper-кода...");
                var provider = new Microsoft.CSharp.CSharpCodeProvider();
                var cp = new System.CodeDom.Compiler.CompilerParameters
                {
                    GenerateInMemory = true,
                    CompilerOptions = "/platform:x86"
                };
                cp.ReferencedAssemblies.Add(ifaceAsm.Location);
                cp.ReferencedAssemblies.Add(xnlAsm.Location);
                cp.ReferencedAssemblies.Add(pipeAsm.Location);
                cp.ReferencedAssemblies.Add(ishAsm.Location);
                cp.ReferencedAssemblies.Add(seqAsm.Location);
                cp.ReferencedAssemblies.Add(pbaAsm.Location);

                var cr = provider.CompileAssemblyFromSource(cp, helperCode);
                if (cr.Errors.HasErrors)
                    throw new Exception("Compile helper error: " + cr.Errors[0].ErrorText);
                Console.WriteLine("[MototrboCore] Helper скомпилирован.");

                Type helperType = cr.CompiledAssembly.GetType("XnlBridgeExecutor");
                Console.WriteLine("[MototrboCore] ReadCodeplug...");
                dynamic resPba = helperType.GetMethod("ReadCodeplug").Invoke(null, new object[] { xnl, pipe });
                Console.WriteLine("[MototrboCore] ReadCodeplug выполнен.");

                dynamic cpData = resPba.CodeplugData;
                if (cpData == null) throw new Exception("No CodeplugData returned");

                var channelsById = new Dictionary<ushort, ChannelInfo>();
                foreach (dynamic part in cpData.DataPartitions)
                {
                    foreach (dynamic blk in part.DataBlocks)
                    {
                        if ((int)blk.BlockType != 4091) continue;
                        byte[] b = (byte[])blk.PacketValue;
                        if (b == null || b.Length < 92) continue;

                        double txMhz = (BitConverter.ToUInt32(b, 36) * 5.0) / 1000000.0;
                        double rxMhz = (BitConverter.ToUInt32(b, 40) * 5.0) / 1000000.0;
                        if (txMhz < 1) continue;

                        string chName = Encoding.Unicode.GetString(b, 60, 32).Trim('\0');
                        ushort blkId = (ushort)blk.BlockID;

                        channelsById[blkId] = new ChannelInfo
                        {
                            Id = blkId,
                            Name = chName,
                            Tx = txMhz.ToString("0.00000", CultureInfo.InvariantCulture),
                            Rx = rxMhz.ToString("0.00000", CultureInfo.InvariantCulture)
                        };
                    }
                }
                Console.WriteLine("[MototrboCore] Каналов: " + channelsById.Count);

                var zoneSlots = new List<ZoneSlot>();
                foreach (dynamic part in cpData.DataPartitions)
                {
                    foreach (dynamic blk in part.DataBlocks)
                    {
                        if ((int)blk.BlockType != 4093) continue;
                        byte[] b = (byte[])blk.PacketValue;
                        if (b == null || b.Length < 10) continue;

                        ushort chId = BitConverter.ToUInt16(b, 8);
                        if (channelsById.ContainsKey(chId))
                        {
                            zoneSlots.Add(new ZoneSlot
                            {
                                SlotOrder = (ushort)blk.BlockID,
                                ChannelId = chId
                            });
                        }
                    }
                }
                Console.WriteLine("[MototrboCore] Слотов зоны: " + zoneSlots.Count);

                var parts = new List<string> { model, serial };
                foreach (var slot in zoneSlots.OrderBy(s => s.SlotOrder))
                {
                    var ch = channelsById[slot.ChannelId];
                    parts.Add(ch.Tx + "|" + ch.Rx);
                }

                return string.Join(";", parts);
            }
            finally
            {
                if (xnl != null) { try { xnl.GetType().GetMethod("Disconnect").Invoke(xnl, null); } catch { } }
                if (pipe != null) { try { ((IDisposable)pipe).Dispose(); } catch { } }
            }
        }

        private class ChannelInfo
        {
            public ushort Id { get; set; }
            public string Name { get; set; }
            public string Tx { get; set; }
            public string Rx { get; set; }
        }

        private class ZoneSlot
        {
            public ushort SlotOrder { get; set; }
            public ushort ChannelId { get; set; }
        }
    }
}