-- Обновление даты ТО и статуса рации (если брак — перевод в ремонт)
UPDATE Radios
SET LastMaintenanceDate = @date,
    Status = CASE WHEN @isPassed = 1 THEN Status ELSE @repairStatus END
WHERE Id = @rid;
