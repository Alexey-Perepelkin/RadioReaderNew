-- Обновление карточки радиостанции по Id
UPDATE Radios
SET InventoryNumber = @inv,
    NetworkId = @net,
    OsName = @os,
    RadioModelId = @model,
    OwnerId = @owner,
    Status = @status,
    ChannelsJson = @json,
    LastReadDate = @read,
    LastMaintenanceDate = @maint,
    Comment = @comment
WHERE Id = @id;
