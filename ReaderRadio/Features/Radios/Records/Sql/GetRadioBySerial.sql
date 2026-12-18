-- Поиск радиостанции по серийному номеру
SELECT * FROM Radios WHERE SerialNumber = @sn LIMIT 1;
