using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Справочник разрешённых рабочих частот с привязкой к службе или конкретному владельцу (подразделению).
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Хранит эталонные частоты и определяет, для какой службы (П, Ш, Э)
    ///   или конкретного подразделения-владельца (Owner, включающего предприятие, отдел и станцию) разрешена частота.
    /// • Откуда берёт данные: Из таблицы AllowedFrequencies в SQLite или Excel-импорта.
    /// • Куда передаёт данные: Передаётся в Database.cs и используется при проверке прошитых каналов радиостанции.
    /// </remarks>
    [Table("AllowedFrequencies")]
    public class AllowedFrequency
    {
        [DisplayName("ID")]
        public int Id { get; set; }

        /// <summary>Внешний ключ на службу (например: П, Ш, Э), если частота общая для всей службы.</summary>
        [DisplayName("ID службы")]
        public int? ServiceId { get; set; }

        /// <summary>Внешний ключ на владельца/подразделение (Owner.Id — предприятие, отдел, станция).</summary>
        [DisplayName("ID владельца")]
        public int? OwnerId { get; set; }

        /// <summary>Частота приёма RX в МГц (например: "151.8250").</summary>
        [DisplayName("Частота RX МГц")]
        public string RxFrequency { get; set; } = string.Empty;

        /// <summary>Частота передачи TX в МГц (если дуплекс — отличается от RX, если симплекс — совпадает с RX).</summary>
        [DisplayName("Частота TX МГц")]
        public string TxFrequency { get; set; } = string.Empty;

        /// <summary>Назначение канала (например: "Маневровый 1", "ПРС", "Ремонтная бригада").</summary>
        [DisplayName("Назначение")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Примечание.</summary>
        [DisplayName("Примечание")]
        public string Comment { get; set; } = string.Empty;

        public override string ToString()
        {
            string freq = RxFrequency == TxFrequency || string.IsNullOrWhiteSpace(TxFrequency)
                ? $"{RxFrequency} МГц"
                : $"RX {RxFrequency} / TX {TxFrequency} МГц";
            return string.IsNullOrWhiteSpace(Description) ? freq : $"{freq} ({Description})";
        }
    }
}
