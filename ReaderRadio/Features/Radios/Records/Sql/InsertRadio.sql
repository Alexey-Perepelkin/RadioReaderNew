-- Добавление новой радиостанции и возврат Id
INSERT INTO Radios (
    SerialNumber, InventoryNumber, NetworkId, OsName, RadioModelId,
    OwnerId, Status, ChannelsJson, LastReadDate, LastMaintenanceDate, Comment
) VALUES (
    @sn, @inv, @net, @os, @model,
    @owner, @status, @json, @read, @maint, @comment
);
SELECT last_insert_rowid();
