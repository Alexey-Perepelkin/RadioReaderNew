INSERT INTO Services (Name, Comment) 
VALUES (@p1, @p2); 
SELECT last_insert_rowid();