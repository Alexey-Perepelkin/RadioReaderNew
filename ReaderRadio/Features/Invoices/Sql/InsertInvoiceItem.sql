-- Вставка позиции накладной
INSERT INTO InvoiceItems (InvoiceId, RadioId, Completeness, Comment)
VALUES (@invId, @radioId, @comp, @comment);
