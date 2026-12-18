-- Вставка шапки накладной и возврат её Id
INSERT INTO Invoices (InvoiceNumber, InvoiceDate, Type, OwnerId, EmployeeId, Comment)
VALUES (@num, @date, @type, @owner, @emp, @comment);
SELECT last_insert_rowid();
