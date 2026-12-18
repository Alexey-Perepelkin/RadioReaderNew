INSERT INTO Enterprises (ShortName, FullName, ServiceId, Comment) 
VALUES (@p1, @p2, @p3, @p4); 
SELECT last_insert_rowid();