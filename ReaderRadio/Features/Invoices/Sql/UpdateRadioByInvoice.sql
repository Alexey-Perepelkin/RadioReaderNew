-- Обновление статуса и владельца радиостанции при проведении накладной
UPDATE Radios
SET Status = @status, OwnerId = COALESCE(@owner, OwnerId)
WHERE Id = @radioId;
