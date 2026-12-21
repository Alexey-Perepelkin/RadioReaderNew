-- Поиск сотрудников по части или полному ФИО с подтягиванием всей организационной иерархии
-- Параметры:
-- @fullNamePattern: шаблон поиска для оператора LIKE (например, '%Иванов%')
SELECT 
    e.Id,
    e.FullName,
    e.BadgeNumber,
    e.BadgeIssueDate,
    e.PositionId,
    e.OwnerId,
    e.MobilePhone,
    e.RailwayPhone,
    e.Comment,
    p.Name AS PositionName,         -- Название должности
    ent.ShortName AS EnterpriseName,-- Краткое наименование предприятия (например, РЦС-1, ТЧЭ-2)
    d.Name AS DepartmentName,       -- Отдел / участок / цех
    st.Name AS StationName,         -- Железнодорожная станция приписки
    srv.Name AS ServiceName         -- Вышестоящая служба (например, ДИС, Т, Ш)
FROM Employees e
LEFT JOIN Positions p ON e.PositionId = p.Id
LEFT JOIN Owners o ON e.OwnerId = o.Id
LEFT JOIN Enterprises ent ON o.EnterpriseId = ent.Id
LEFT JOIN Departments d ON o.DepartmentId = d.Id
LEFT JOIN Stations st ON o.StationId = st.Id
LEFT JOIN Services srv ON ent.ServiceId = srv.Id
WHERE e.FullName LIKE @fullNamePattern
ORDER BY e.FullName ASC;
