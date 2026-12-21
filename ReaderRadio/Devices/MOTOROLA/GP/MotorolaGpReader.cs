using System;
using System.Collections.Generic;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Драйвер считывания радиостанций Motorola GP340 по COM-порту.
    /// Координирует работу протокола Gp340PortProtocol и парсера MotorolaGpMemoryParser.
    /// </summary>
    public class MotorolaGpReader : IRadioReader
    {
        public string ReaderName => "Motorola GP)";
        public string Manufacturer => "Motorola";

        public ReadRadioResult Read(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName) ||
                !portName.Trim().StartsWith("COM", StringComparison.OrdinalIgnoreCase))
            {
                return ReadRadioResult.Fail("Поддерживаются только COM-порты (например, COM4).");
            }

            try
            {
                using (var radio = new Gp340PortProtocol(portName.Trim().ToUpper()))
                {
                    // 1. Открываем порт и устанавливаем связь по шине SBEP
                    radio.Open();
                    radio.InitSession();

                    // 2. Считываем два блока по 64 байта (итого 128 байт) с заводской информацией (адреса 0x0180 и 0x01C0)
                    byte[] id1 = radio.ReadExtBlock(0x0180, 0x40);
                    byte[] id2 = radio.ReadExtBlock(0x01C0, 0x40);
                    if (id1 == null || id2 == null)
                        return ReadRadioResult.Fail($"Нет ответа от GP340 на порту {portName}");

                    byte[] idBuf = new byte[128];
                    Array.Copy(id1, 0, idBuf, 0, 64);
                    Array.Copy(id2, 0, idBuf, 64, 64);

                    var (model, serial) = MotorolaGpMemoryParser.ParseRadioInfo(idBuf);

                    // 3. Считываем 4 блока по 64 байта (256 байт), где хранится таблица 16 каналов (адреса 0x0440..0x0500)
                    var chList = new List<byte>();
                    foreach (ushort addr in new ushort[] { 0x0440, 0x0480, 0x04C0, 0x0500 })
                    {
                        byte[] blk = radio.ReadExtBlock(addr, 0x40);
                        if (blk == null)
                            return ReadRadioResult.Fail($"Сбой чтения блока памяти 0x{addr:X4}");

                        chList.AddRange(blk);
                    }

                    // 4. Расшифровываем байты в список каналов RX/TX/PL и возвращаем результат
                    var channels = MotorolaGpMemoryParser.ParseChannels(chList.ToArray());

                    return new ReadRadioResult
                    {
                        IsSuccess = true,
                        ModelName = model,
                        SerialNumber = serial,
                        Channels = channels
                    };
                }
            }
            catch (Exception ex)
            {
                return ReadRadioResult.Fail(ex.Message);
            }
        }
    }
}
