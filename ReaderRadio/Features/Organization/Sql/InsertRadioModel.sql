INSERT INTO RadioModels (Name, Manufacturer,DeviceType, FrequencyBand, Comment) 
VALUES (@p1, @p2, @p3, @p4, @p5); 
SELECT last_insert_rowid();