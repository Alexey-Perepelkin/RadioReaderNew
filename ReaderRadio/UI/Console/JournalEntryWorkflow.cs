using System;
using System.Collections.Generic;
using ReaderRadio.Data;
using ReaderRadio.Data.Repositories;
using ReaderRadio.Models;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>Консольный модуль оформления накладных (приёмка и выдача радиостанций).</summary>
    public class JournalEntryWorkflow : IConsoleMenuModule
    {
        private readonly InvoiceRepository _invoiceRepo;
        private readonly RadioRepository _radioRepo;

        public JournalEntryWorkflow(DatabaseContext db)
        {
            _invoiceRepo = new InvoiceRepository(db);
            _radioRepo = new RadioRepository(db);
        }


        public char HotKey => '7';
        public string Title => "Оформление накладной (приёмка / выдача радиостанций)";

        public void Run()
        {
            ConsoleUiHelper.PrintHeader("ОФОРМЛЕНИЕ НАКЛАДНОЙ");

            System.Console.Write("Номер накладной: ");
            string num = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(num)) return;

            System.Console.Write("Тип операции (1 - Приёмка на склад, 2 - Выдача в работу): ");
            string typeRaw = System.Console.ReadLine()?.Trim();
            InvoiceType type = typeRaw == "1" ? InvoiceType.Acceptance : InvoiceType.Issuance;

            int ownerId = ConsoleUiHelper.ReadInt("Id владельца/подразделения (0 - пропустить): ");
            int empId = ConsoleUiHelper.ReadInt("Id сотрудника (0 - пропустить): ");

            System.Console.Write("Примечание к накладной: ");
            string comment = System.Console.ReadLine()?.Trim();

            var invoice = new Invoice
            {
                InvoiceNumber = num,
                InvoiceDate = DateTime.Now,
                Type = type,
                OwnerId = ownerId > 0 ? ownerId : (int?)null,
                EmployeeId = empId > 0 ? empId : (int?)null,
                Comment = comment,
                Items = new List<InvoiceItem>()
            };

            while (true)
            {
                System.Console.Write("\nСерийный номер радиостанции (Enter — завершить ввод строк): ");
                string sn = System.Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(sn)) break;

                var radio = _radioRepo.GetBySerialNumber(sn);
                if (radio == null)
                {
                    System.Console.WriteLine($"[!] Радиостанция с S/N '{sn}' не найдена в базе.");
                    continue;
                }

                System.Console.Write("Комплектность (например: АКБ, антенна, клипса): ");
                string comp = System.Console.ReadLine()?.Trim();

                invoice.Items.Add(new InvoiceItem { RadioId = radio.Id, Completeness = comp });
                System.Console.WriteLine($"[+] Добавлена: {sn} (текущий статус: {radio.Status})");
            }

            if (invoice.Items.Count == 0)
            {
                ConsoleUiHelper.Pause("Накладная отменена: не добавлено ни одной радиостанции.");
                return;
            }

            int savedId = _invoiceRepo.SaveInvoice(invoice);
            ConsoleUiHelper.Pause($"Накладная №{invoice.InvoiceNumber} сохранена (Id={savedId}), статусы раций обновлены!");
        }
    }
}
