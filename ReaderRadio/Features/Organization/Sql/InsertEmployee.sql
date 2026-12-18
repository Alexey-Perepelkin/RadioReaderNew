INSERT INTO Employees (FullName, BadgeNumber, PositionId, OwnerId, MobilePhone, RailwayPhone, Comment) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7); 
SELECT last_insert_rowid();