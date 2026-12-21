using System;

namespace ReaderRadio.Devices.IcomF3G
{
    /// <summary>
    /// Драйвер считывания и записи серийного номера для радиостанций ICOM серии IC-F3G / IC-F4G.
    /// </summary>
    public class IcomF3GReader : IRadioReader, ISerialNumberWriter
    {
        public string ReaderName => "ICOM";
        public string Manufacturer => "ICOM";

        public ReadRadioResult Read(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName) ||
                !portName.Trim().StartsWith("COM", StringComparison.OrdinalIgnoreCase))
            {
                return ReadRadioResult.Fail("Поддерживаются только COM-порты (например, COM4).");
            }

            try
            {
                using (var protocol = new IcomF3GPortProtocol(portName.Trim().ToUpper()))
                {
                    protocol.Open();
                    byte[] modelBytes = protocol.IdentifyModel();
                    byte[] eeprom = protocol.ReadEepromDump(modelBytes, out _);

                    string modelName = IcomF3GMemoryParser.ParseModelName(modelBytes);
                    string serialNumber = IcomF3GMemoryParser.ParseSerialNumber(eeprom);
                    var channels = IcomF3GMemoryParser.ParseChannels(eeprom);

                    return new ReadRadioResult
                    {
                        IsSuccess = true,
                        ModelName = modelName,
                        SerialNumber = serialNumber,
                        Channels = channels
                    };
                }
            }
            catch (Exception ex)
            {
                return ReadRadioResult.Fail(ex.Message);
            }
        }

        public bool WriteSerialNumber(string connectionTarget, string newSerialNumber, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(connectionTarget) ||
                !connectionTarget.Trim().StartsWith("COM", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Запись поддерживается только через COM-порт.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(newSerialNumber) || newSerialNumber.Trim().Length > 7)
            {
                errorMessage = "Серийный номер ICOM должен содержать от 1 до 7 символов.";
                return false;
            }

            try
            {
                using (var protocol = new IcomF3GPortProtocol(connectionTarget.Trim().ToUpper()))
                {
                    protocol.Open();
                    byte[] modelBytes = protocol.IdentifyModel();
                    byte[] eeprom = protocol.ReadEepromDump(modelBytes, out _);

                    protocol.WriteOpeningSerial(modelBytes, eeprom, newSerialNumber.Trim());
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
