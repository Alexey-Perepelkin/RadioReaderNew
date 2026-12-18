namespace ReaderRadio.Models
{
    /// <summary>
    /// Текущий статус радиостанции в системе учета.
    /// </summary>
    public enum RadioStatus
    {
        /// <summary>В эксплуатации (выдана в подразделение/сотруднику).</summary>
        InUse = 1,

        /// <summary>На складе (в резерве, готова к выдаче).</summary>
        InStock = 2,

        /// <summary>В ремонте или на диагностике.</summary>
        InRepair = 3,

        /// <summary>Списана (непригодна к дальнейшему использованию).</summary>
        WrittenOff = 4
    }

    /// <summary>
    /// Тип движения оборудования по накладной.
    /// </summary>
    public enum InvoiceType
    {
        /// <summary>Приемка на склад / в ремонт.</summary>
        Acceptance = 1,

        /// <summary>Выдача в эксплуатацию / после ремонта.</summary>
        Issuance = 2
    }
}
