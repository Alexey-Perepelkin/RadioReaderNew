-- Шапки накладных (приёмка, выдача, перемещение)
CREATE TABLE IF NOT EXISTS Invoice (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DocumentNumber TEXT NOT NULL,
    DocumentDate TEXT NOT NULL,
    OperationType INTEGER NOT NULL,
    FromDepartmentId INTEGER,
    ToDepartmentId INTEGER,
    IssuerEmployeeId INTEGER,
    ReceiverEmployeeId INTEGER,
    Comment TEXT,
    FOREIGN KEY (FromDepartmentId) REFERENCES Department(Id) ON DELETE SET NULL,
    FOREIGN KEY (ToDepartmentId) REFERENCES Department(Id) ON DELETE SET NULL,
    FOREIGN KEY (IssuerEmployeeId) REFERENCES Employee(Id) ON DELETE SET NULL,
    FOREIGN KEY (ReceiverEmployeeId) REFERENCES Employee(Id) ON DELETE SET NULL
);

-- Строки табличной части накладной
CREATE TABLE IF NOT EXISTS InvoiceItem (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceId INTEGER NOT NULL,
    RadioId INTEGER NOT NULL,
    Comment TEXT,
    FOREIGN KEY (InvoiceId) REFERENCES Invoice(Id) ON DELETE CASCADE,
    FOREIGN KEY (RadioId) REFERENCES RadioRecord(Id) ON DELETE RESTRICT
);
