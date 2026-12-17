namespace ReaderRadio.Data.Schema
{
    /// <summary>
    /// SQL-схема таблиц метрологии (замеры, нормы) и учета ремонтов (узлы, детали, акты).
    /// </summary>
    internal static class MaintenanceSchema
    {
        public static string GetSql()
        {
            return @"
                CREATE TABLE IF NOT EXISTS ModelParameterNorms (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RadioModelId INTEGER NOT NULL UNIQUE,
                    TxPowerNominalMin REAL,
                    TxPowerNominalMax REAL,
                    TxPowerHighMin REAL,
                    TxPowerHighMax REAL,
                    FrequencyDeviationMin REAL,
                    FrequencyDeviationMax REAL,
                    TxThdMin REAL,
                    TxThdMax REAL,
                    ModInputMin REAL,
                    ModInputMax REAL,
                    MaxDeviationMin REAL,
                    MaxDeviationMax REAL,
                    RxSensitivityMin REAL,
                    RxSensitivityMax REAL,
                    RxAudioPowerVMin REAL,
                    RxAudioPowerVMax REAL,
                    RxAudioPowerWDefault TEXT,
                    SelectivityDbDefault TEXT,
                    RxThdMin REAL,
                    RxThdMax REAL,
                    SquelchMin REAL,
                    SquelchMax REAL,
                    StandbyCurrentMaDefault TEXT,
                    RxCurrentMaMin REAL,
                    RxCurrentMaMax REAL,
                    LowBatteryAlarmVDefault TEXT,
                    FOREIGN KEY (RadioModelId) REFERENCES RadioModels(Id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS RadioMeasurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RadioId INTEGER NOT NULL,
                    MeasuredDate TEXT NOT NULL,
                    BatterySerial TEXT,
                    BatteryCapacityPercent TEXT,
                    TxPowerNominal TEXT,
                    TxPowerHigh TEXT,
                    FrequencyDeviationHz TEXT,
                    TxThdPercent TEXT,
                    ModInputSensitivityMv TEXT,
                    MaxDeviationKhz TEXT,
                    RxSensitivityUv TEXT,
                    RxAudioPowerV TEXT,
                    RxAudioPowerW TEXT,
                    SelectivityDb TEXT,
                    RxThdPercent TEXT,
                    SquelchThresholdUv TEXT,
                    StandbyCurrentMa TEXT,
                    RxCurrentMa TEXT,
                    TxCurrentHighA TEXT,
                    LowBatteryAlarmV TEXT,
                    ChargerStatus TEXT,
                    SpeakerMicStatus TEXT,
                    IsPassed INTEGER NOT NULL DEFAULT 1,
                    Comment TEXT,
                    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS Assemblies (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Comment TEXT
                );

                CREATE TABLE IF NOT EXISTS Parts (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AssemblyId INTEGER NOT NULL,
                    Name TEXT NOT NULL,
                    PartNumber TEXT,
                    Comment TEXT,
                    FOREIGN KEY (AssemblyId) REFERENCES Assemblies(Id) ON DELETE RESTRICT
                );

                CREATE TABLE IF NOT EXISTS PartModelCompatibilities (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PartId INTEGER NOT NULL,
                    RadioModelId INTEGER NOT NULL,
                    Comment TEXT,
                    FOREIGN KEY (PartId) REFERENCES Parts(Id) ON DELETE CASCADE,
                    FOREIGN KEY (RadioModelId) REFERENCES RadioModels(Id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS RepairLogs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RadioId INTEGER NOT NULL,
                    RepairDate TEXT NOT NULL,
                    ActNumber TEXT,
                    FaultDescription TEXT,
                    WorkPerformed TEXT,
                    AssemblyId INTEGER,
                    PartId INTEGER,
                    Comment TEXT,
                    FOREIGN KEY (RadioId) REFERENCES Radios(Id) ON DELETE CASCADE,
                    FOREIGN KEY (AssemblyId) REFERENCES Assemblies(Id) ON DELETE SET NULL,
                    FOREIGN KEY (PartId) REFERENCES Parts(Id) ON DELETE SET NULL
                );";
        }
    }
}
