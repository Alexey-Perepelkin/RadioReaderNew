if ([IntPtr]::Size -ne 4) {
    & "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy Bypass -File $PSCommandPath
    exit $LASTEXITCODE
}
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$cpsDir = if ($env:MOTOTRBO_LIBS) { $env:MOTOTRBO_LIBS } else { Join-Path $PSScriptRoot "MototrboLibs" }
$logFile = Join-Path $PSScriptRoot "read_DP.log"

#$cpsDir = "C:\Program Files (x86)\Motorola\MOTOTRBO CPS 2.0"
#$logFile = "C:\RadioScript\radio_log.txt"

"" | Out-File -Encoding utf8 $logFile

function Write-Log($msg) {
    Write-Host $msg
    $msg | Out-File -Encoding utf8 -Append $logFile
}

$onAssemblyResolve = [System.ResolveEventHandler]{
    param($sender, $args)
    $dllName = ($args.Name -split ',')[0] + ".dll"
    $path = Join-Path $cpsDir $dllName
    if (Test-Path $path) { return [Reflection.Assembly]::LoadFrom($path) }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($onAssemblyResolve)

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$xnl = $null
$pipe = $null

try {
    $pipeAsm  = [Reflection.Assembly]::LoadFrom("$cpsDir\Common.Communication.CommunicationPipe.dll")
    $xnlAsm   = [Reflection.Assembly]::LoadFrom("$cpsDir\Common.Communication.XNL.dll")
    $ifaceAsm = [Reflection.Assembly]::LoadFrom("$cpsDir\Common.Communication.CommonInterface.dll")
    $ishAsm   = [Reflection.Assembly]::LoadFrom("$cpsDir\Common.Communication.IshHandler.dll")
    $seqAsm   = [Reflection.Assembly]::LoadFrom("$cpsDir\Common.Communication.PcrSequenceManager.dll")
    $pbaAsm   = [Reflection.Assembly]::LoadFrom("$cpsDir\Pba.dll")

    $ip = [System.Net.IPAddress]::Parse("192.168.10.1")
    $tcpType = $pipeAsm.GetType("Motorola.Common.Communication.CommunicationPipe.TcpClientCommPipe")
    $pipe = [Activator]::CreateInstance($tcpType, [object[]]@($ip, [int]8002, [int]5000, $true))

    $xnlType = $xnlAsm.GetType("Motorola.Common.Communication.Xnl")
    $xnl = [Activator]::CreateInstance($xnlType)
    $xnl.Connect($pipe)

    $txM = $xnl.SendDataMessage([byte[]]@(0x00, 0x10, 0x00), 3)
    $respM = $xnl.ReceiveDataMessage(2000, $txM)
    $model = if ($respM -and $respM.Length -gt 3) { [System.Text.Encoding]::ASCII.GetString($respM, 3, $respM.Length - 3).Trim([char]0) } else { "Not found" }

    $txS = $xnl.SendDataMessage([byte[]]@(0x00, 0x11, 0x00), 3)
    $respS = $xnl.ReceiveDataMessage(2000, $txS)
    $serial = if ($respS -and $respS.Length -gt 3) { [System.Text.Encoding]::ASCII.GetString($respS, 3, $respS.Length - 3).Trim([char]0) } else { "Not found" }

    Write-Log "`n Model: $model"
    Write-Log "Serial: $serial `n"

    $csharpCode = @"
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
}
"@
    Add-Type -TypeDefinition $csharpCode -ReferencedAssemblies @(
        $ifaceAsm.Location,
        $xnlAsm.Location,
        $pipeAsm.Location,
        $ishAsm.Location,
        $seqAsm.Location,
        $pbaAsm.Location
    )

    $resPba = [XnlBridgeExecutor]::ReadCodeplug($xnl, $pipe)
    $cpData = $resPba.CodeplugData
    if (-not $cpData) { throw "No CodeplugData returned" }

    # Вспомогательная функция расшифровки субтона (CTCSS / DPL) из 16-битного слова MOTOTRBO
function Format-MotoTone([uint16]$val) {
    if ($val -eq 0 -or $val -eq 0xFFFF) { return "" }

    # Стандартный аналоговый субтон CTCSS (хранится в десятых долях Гц, например 885 = 88.5)
    if ($val -ge 600 -and $val -le 2600) {
        return ($val / 10.0).ToString("0.0", [System.Globalization.CultureInfo]::InvariantCulture)
    }

    # Цифровой код DPL (если старшие биты установлены, младшие 9 бит — восьмеричный код DPL)
    if (($val -band 0x8000) -ne 0) {
        $octal = [Convert]::ToString(($val -band 0x01FF), 8).PadLeft(3, '0')
        $inv = if (($val -band 0x4000) -ne 0) { "I" } else { "N" }
        return "D$octal$inv"
    }

    return ""
}

            # 1. Собираем каналы (BlockType = 4091) в словарь по BlockID
    $channelsById = @{}
    foreach ($part in $cpData.DataPartitions) {
        foreach ($blk in $part.DataBlocks) {
            if ($blk.BlockType -ne 4091) { continue }
            $b = $blk.PacketValue
            if (-not $b -or $b.Length -lt 92) { continue }

            $txMhz = ([BitConverter]::ToUInt32($b, 36) * 5.0) / 1000000.0
            $rxMhz = ([BitConverter]::ToUInt32($b, 40) * 5.0) / 1000000.0
            if ($txMhz -lt 1) { continue }

            $chName = [System.Text.Encoding]::Unicode.GetString($b, 60, 32).Trim([char]0)
            $blkId = [uint16]$blk.BlockID

            # В байте $b[52] хранятся биты включения субтонов:
            # 0x40 — включен субтон передачи (TX PL)
            # 0x10 — включен субтон приема (RX PL)
            $flags52 = $b[52]
            $hasTxPl = (($flags52 -band 0x40) -ne 0)
            $hasRxPl = (($flags52 -band 0x10) -ne 0)

            $txTone = if ($hasTxPl) { Format-MotoTone ([BitConverter]::ToUInt16($b, 48)) } else { "" }
            $rxTone = if ($hasRxPl) { Format-MotoTone ([BitConverter]::ToUInt16($b, 50)) } else { "" }

            $toneStr = ""
            if ($rxTone -or $txTone) {
                $toneStr = if ($rxTone -eq $txTone) { $rxTone } else { "$rxTone/$txTone" }
            }

            $channelsById[$blkId] = [PSCustomObject]@{
                ID   = $blkId
                Name = $chName
                TX   = $txMhz.ToString("0.00000")
                RX   = $rxMhz.ToString("0.00000")
                Tone = $toneStr
            }
        }
    }
	     # 2. Индексируем все слоты (BlockType = 4093) по их BlockID
    $slotsById = @{}
    foreach ($part in $cpData.DataPartitions) {
        foreach ($blk in $part.DataBlocks) {
            if ($blk.BlockType -eq 4093 -and $blk.PacketValue -and $blk.PacketValue.Length -ge 10) {
                $slotsById[[uint16]$blk.BlockID] = $blk.PacketValue
            }
        }
    }

    # Находим первую зону (BlockType = 4092 с минимальным BlockID) и берем ID её начального слота (байты 10..11)
    $firstZoneBlk = $null
    foreach ($part in $cpData.DataPartitions) {
        foreach ($blk in $part.DataBlocks) {
            if ($blk.BlockType -eq 4092 -and $blk.PacketValue -and $blk.PacketValue.Length -ge 12) {
                if ($null -eq $firstZoneBlk -or [uint16]$blk.BlockID -lt [uint16]$firstZoneBlk.BlockID) {
                    $firstZoneBlk = $blk
                }
            }
        }
    }

    # Идем строго по связному списку слотов первой зоны до конца цепочки (00-00-00-00)
    $orderedChannelIds = @()
    if ($null -ne $firstZoneBlk -and [BitConverter]::ToUInt16($firstZoneBlk.PacketValue, 8) -eq 4093) {
        $currSlotId = [BitConverter]::ToUInt16($firstZoneBlk.PacketValue, 10)
        $visited = @{}

        while ($slotsById.ContainsKey($currSlotId) -and -not $visited.ContainsKey($currSlotId)) {
            $visited[$currSlotId] = $true
            $sb = $slotsById[$currSlotId]

            $chId = [BitConverter]::ToUInt16($sb, 8)
            if ($channelsById.ContainsKey($chId)) {
                $orderedChannelIds += $chId
            }

            # Байты 0..1 = тип следующего блока (0x0FFD = 4093), байты 2..3 = ID следующего слота
            $nextType = [BitConverter]::ToUInt16($sb, 0)
            if ($nextType -ne 4093) { break }
            $currSlotId = [BitConverter]::ToUInt16($sb, 2)
        }
    }

    # 3. Выводим каналы первой зоны в точном порядке их следования в рации
    $posNum = 1
    foreach ($chId in $orderedChannelIds) {
        $ch = $channelsById[$chId]
        Write-Log ("{0}|{1}|{2}|{3}|{4}" -f $posNum, $ch.TX, $ch.RX, $ch.Name, $ch.Tone)
        $posNum++
    }
    Write-Log("`n")



	
}
catch {
    Write-Log "Error: $($_.Exception.Message)"
    if ($_.Exception.InnerException) {
        Write-Log "Inner: $($_.Exception.InnerException.Message)"
    }
}
finally {
    if ($xnl) { try { $xnl.Disconnect() } catch {} }
    if ($pipe) { try { $pipe.Dispose() } catch {} }
    $sw.Stop()
    Write-Log "Elapsed: $($sw.Elapsed.TotalSeconds.ToString('0.000')) sec"
}
