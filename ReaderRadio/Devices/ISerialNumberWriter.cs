namespace ReaderRadio.Devices
{
    /// <summary>
    /// Опциональный интерфейс для драйверов, поддерживающих запись серийного номера в память рации.
    /// </summary>
    public interface ISerialNumberWriter
    {
        bool WriteSerialNumber(string connectionTarget, string newSerialNumber, out string errorMessage);
    }
}
