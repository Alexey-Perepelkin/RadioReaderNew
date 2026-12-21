using System.ComponentModel;

namespace ReaderRadio.Core
{
    /// <summary>
    /// Тип складской операции по накладной.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Разделяет документы на приёмку рации от владельца и выдачу рации владельцу.
    /// • Откуда берёт данные: Выбирается пользователем при оформлении накладной в MenuInvoices.cs и хранится в таблице Invoices.
    /// • Куда передаёт данные: Передаётся в Invoice.cs и определяет логику смены статуса рации в Database.cs.
    /// </remarks>
    public enum InvoiceType
    {
        [Description("Приемка (от владельца)")]
        Acceptance = 1,

        [Description("Выдача (владельцу)")]
        Issuance = 2
    }
}
