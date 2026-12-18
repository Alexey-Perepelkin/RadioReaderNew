-- Эталонные нормы параметров для моделей радиостанций
CREATE TABLE IF NOT EXISTS ModelParameterNorms (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ModelId INTEGER NOT NULL,
    ParameterName TEXT NOT NULL,
    MinValue REAL,
    MaxValue REAL,
    Unit TEXT,
    FOREIGN KEY (ModelId) REFERENCES RadioModels(Id) ON DELETE CASCADE
);

-- Журнал инструментальных замеров параметров
CREATE TABLE IF NOT EXISTS RadioMeasurements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RadioId INTEGER NOT NULL,
    MeasurementDate TEXT NOT NULL,
    ParameterName TEXT NOT NULL,
    MeasuredValue REAL NOT NULL,
    IsPassed INTEGER NOT NULL DEFAULT 1,
    EmployeeId INTEGER,
    Comment TEXT,
    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE CASCADE,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE SET NULL
);

-- Справочник сборочных единиц (узлов)
CREATE TABLE IF NOT EXISTS Assemblies (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);

-- Справочник комплектующих и запчастей
CREATE TABLE IF NOT EXISTS Parts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AssemblyId INTEGER,
    Name TEXT NOT NULL,
    PartNumber TEXT,
    FOREIGN KEY (AssemblyId) REFERENCES Assemblies(Id) ON DELETE SET NULL
);

-- Таблица совместимости запчастей с моделями радиостанций
CREATE TABLE IF NOT EXISTS PartModelCompatibilities (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PartId INTEGER NOT NULL,
    ModelId INTEGER NOT NULL,
    FOREIGN KEY (PartId) REFERENCES Parts(Id) ON DELETE CASCADE,
    FOREIGN KEY (ModelId) REFERENCES RadioModels(Id) ON DELETE CASCADE
);

-- Журнал ремонтов и замен деталей
CREATE TABLE IF NOT EXISTS RepairLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RadioId INTEGER NOT NULL,
    RepairDate TEXT NOT NULL,
    FaultDescription TEXT,
    WorkPerformed TEXT,
    PartId INTEGER,
    EmployeeId INTEGER,
    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE CASCADE,
    FOREIGN KEY (PartId) REFERENCES Parts(Id) ON DELETE SET NULL,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE SET NULL
);
