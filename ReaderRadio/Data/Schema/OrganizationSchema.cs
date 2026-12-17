namespace ReaderRadio.Data.Schema
{
    /// <summary>
    /// SQL-схема таблиц организационной структуры и персонала.
    /// </summary>
    internal static class OrganizationSchema
    {
        public static string GetSql()
        {
            return @"
                CREATE TABLE IF NOT EXISTS Services (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Comment TEXT
                );

                CREATE TABLE IF NOT EXISTS Enterprises (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ShortName TEXT NOT NULL,
                    FullName TEXT,
                    ServiceId INTEGER NOT NULL,
                    Comment TEXT,
                    FOREIGN KEY (ServiceId) REFERENCES Services(Id) ON DELETE RESTRICT
                );

                CREATE TABLE IF NOT EXISTS Departments (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Comment TEXT
                );

                CREATE TABLE IF NOT EXISTS Stations (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Comment TEXT
                );

                CREATE TABLE IF NOT EXISTS Owners (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    EnterpriseId INTEGER NOT NULL,
                    DepartmentId INTEGER,
                    StationId INTEGER,
                    Comment TEXT,
                    FOREIGN KEY (EnterpriseId) REFERENCES Enterprises(Id) ON DELETE RESTRICT,
                    FOREIGN KEY (DepartmentId) REFERENCES Departments(Id) ON DELETE SET NULL,
                    FOREIGN KEY (StationId) REFERENCES Stations(Id) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS Positions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Comment TEXT
                );

                CREATE TABLE IF NOT EXISTS Employees (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FullName TEXT NOT NULL,
                    BadgeNumber TEXT,
                    PositionId INTEGER,
                    OwnerId INTEGER,
                    MobilePhone TEXT,
                    RailwayPhone TEXT,
                    Comment TEXT,
                    FOREIGN KEY (PositionId) REFERENCES Positions(Id) ON DELETE SET NULL,
                    FOREIGN KEY (OwnerId) REFERENCES Owners(Id) ON DELETE SET NULL
                );";
        }
    }
}
