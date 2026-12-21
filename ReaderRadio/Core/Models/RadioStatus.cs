using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Текущий статус радиостанции в жизненном цикле учета.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Определяет состояние рации (на складе, в работе, в ремонте, списана).
    /// • Откуда берёт данные: Хранится в виде числа в таблице Radios и обновляется при проведении накладных и замеров ТО.
    /// • Куда передаёт данные: Передаётся в RadioRecord.cs и используется в Database.cs и ConsoleUI.
    /// </remarks>
    public enum RadioStatus
    {
        [Description("На складе / В мастерской")]
        InStock = 0,

        [Description("В эксплуатации")]
        InUse = 1,

        [Description("В ремонте / Неисправна")]
        InRepair = 2,

        [Description("Списана")]
        Decommissioned = 3
    }
}
