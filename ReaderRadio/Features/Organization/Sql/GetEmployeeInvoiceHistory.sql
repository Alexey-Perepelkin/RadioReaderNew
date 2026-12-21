-- Получение полной истории операций по конкретному сотруднику:
-- когда, какую радиостанцию, в какой комплектации и по какой накладной он приносил (приёмка) или забирал (выдача)
-- Параметры:
-- @employeeId: уникальный ID сотрудника (Employees.Id)
SELECT 
    i.Id AS InvoiceId,
    i.InvoiceNumber,                -- Номер накладной / акта
    i.InvoiceDate,                  -- Дата оформления операции
    i.Type AS InvoiceType,          -- Тип операции (0 - Приёмка / принес, 1 - Выдача / забрал)
    i.Comment AS InvoiceComment,    -- Общий комментарий к накладной
    ii.RadioId,                     -- ID радиостанции
    r.SerialNumber,                 -- Заводской (серийный) номер радиостанции
    rm.Name AS RadioModelName,      -- Модель радиостанции
    ii.Completeness,                -- Комплектность (АКБ, антенна, клипса, тангента и т.д.)
    ii.Comment AS ItemComment       -- Примечание по конкретной радиостанции в накладной
FROM Invoices i
JOIN InvoiceItems ii ON ii.InvoiceId = i.Id
LEFT JOIN Radios r ON ii.RadioId = r.Id
LEFT JOIN RadioModels rm ON r.ModelId = rm.Id
WHERE i.EmployeeId = @employeeId
ORDER BY i.InvoiceDate DESC, i.Id DESC;
