-- Справочник моделей радиостанций
CREATE TABLE IF NOT EXISTS RadioModels (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Manufacturer TEXT,
    DeviceType TEXT,
    FrequencyBand TEXT,
    Comment TEXT
);

-- Основной реестр радиостанций
CREATE TABLE IF NOT EXISTS Radios (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SerialNumber TEXT NOT NULL UNIQUE,
    InventoryNumber TEXT,
    NetworkId TEXT,
    OsName TEXT,
    RadioModelId INTEGER NOT NULL,
    OwnerId INTEGER,
    Status INTEGER NOT NULL DEFAULT 2,
    ChannelsJson TEXT,
    LastReadDate TEXT,
    LastMaintenanceDate TEXT,
    Comment TEXT,
    FOREIGN KEY (RadioModelId) REFERENCES RadioModels(Id) ON DELETE RESTRICT,
    FOREIGN KEY (OwnerId) REFERENCES Owners(Id) ON DELETE SET NULL
);
CREATE INDEX IF NOT EXISTS IX_Radios_SerialNumber ON Radios(SerialNumber);
CREATE INDEX IF NOT EXISTS IX_Radios_InventoryNumber ON Radios(InventoryNumber);

-- Журнал истории прошитых частот и каналов
CREATE TABLE IF NOT EXISTS RadioFrequencyHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RadioId INTEGER NOT NULL,
    RecordedDate TEXT NOT NULL,
    ChannelsJson TEXT,
    Comment TEXT,
    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE CASCADE
);

-- Справочник разрешённых частот
CREATE TABLE IF NOT EXISTS AllowedFrequencies (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EnterpriseId INTEGER NOT NULL,
    Frequency REAL NOT NULL,
    ChannelPurpose TEXT,
    PermitInfo TEXT,
    FOREIGN KEY (EnterpriseId) REFERENCES Enterprises(Id) ON DELETE CASCADE
);
