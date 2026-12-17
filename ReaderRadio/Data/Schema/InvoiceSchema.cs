namespace ReaderRadio.Data.Schema
{
    /// <summary>
    /// SQL-схема таблиц движения оборудования (накладных).
    /// </summary>
    internal static class InvoiceSchema
    {
        public static string GetSql()
        {
            return @"
                CREATE TABLE IF NOT EXISTS Invoices (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvoiceNumber TEXT NOT NULL,
                    InvoiceDate TEXT NOT NULL,
                    Type INTEGER NOT NULL,
                    OwnerId INTEGER,
                    EmployeeId INTEGER,
                    Comment TEXT,
                    FOREIGN KEY (OwnerId) REFERENCES Owners(Id) ON DELETE SET NULL,
                    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS InvoiceItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvoiceId INTEGER NOT NULL,
                    RadioId INTEGER NOT NULL,
                    Completeness TEXT,
                    Comment TEXT,
                    FOREIGN KEY (InvoiceId) REFERENCES Invoices(Id) ON DELETE CASCADE,
                    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE RESTRICT
                );";
        }
    }
}
