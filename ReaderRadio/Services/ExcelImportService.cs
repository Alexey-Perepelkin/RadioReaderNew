using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Метаданные редактируемого столбца целевой таблицы SQLite.
    /// </summary>
    public class TargetColumnInfo
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public bool IsNotNull { get; set; }
        public string ReferencedTable { get; set; } // Имя связанного справочника (если задан Foreign Key)
    }

    /// <summary>
    /// Итоговая статистика выполненного импорта.
    /// </summary>
    public class ImportSummary
    {
        public int ImportedCount { get; set; }
        public int SkippedDuplicatesCount { get; set; }
        public int SkippedMissingRefCount { get; set; }
        public HashSet<string> MissingReferences { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Сервис построчного переноса данных из Excel и Access в SQLite
    /// с проверкой дубликатов, автоматическим ID и подстановкой ID из связанных справочников.
    /// </summary>
    public class ExcelImportService
    {
        private readonly string _sqliteConnStr;
        private readonly OleDbSourceReader _sourceReader = new OleDbSourceReader();

        // По каким текстовым полям искать запись в каждом справочнике
        private static readonly Dictionary<string, string[]> LookupCols = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Enterprises"] = new[] { "ShortName", "FullName" },
            ["Employees"] = new[] { "FullName", "BadgeNumber" },
            ["Radios"] = new[] { "SerialNumber", "InventoryNumber" },
            ["Invoices"] = new[] { "InvoiceNumber" }
        };

        // Простые справочники из одного поля Name, куда можно безопасно автодобавлять новые записи
        private static readonly HashSet<string> AutoCreatable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Services", "Departments", "Stations", "Positions", "RadioModels", "Assemblies"
        };

        public ExcelImportService(string sqliteConnectionString) =>
            _sqliteConnStr = sqliteConnectionString ?? throw new ArgumentNullException(nameof(sqliteConnectionString));

        public List<string> GetSourceTablesOrSheets(string path) => _sourceReader.GetTablesOrSheets(path);
        public List<string> GetSourceColumns(string path, string source) => _sourceReader.GetColumns(path, source);

        /// <summary>
        /// Возвращает список столбцов таблицы SQLite (кроме автоинкрементного Id) и их связи со справочниками.
        /// </summary>
        public List<TargetColumnInfo> GetEditableTargetColumns(string table)
        {
            var list = new List<TargetColumnInfo>();
            string safe = table.Replace("]", "]]");

            using (var conn = new SQLiteConnection(_sqliteConnStr))
            {
                conn.Open();

                // 1. Получаем карту внешних ключей таблицы: [колонка] -> [связанный_справочник]
                var fks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new SQLiteCommand($"PRAGMA foreign_key_list([{safe}]);", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) fks[r["from"].ToString()] = r["table"].ToString();

                // 2. Считываем описание колонок, пропуская Primary Key (Id генерируется автоматически)
                using (var cmd = new SQLiteCommand($"PRAGMA table_info([{safe}]);", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (Convert.ToInt32(r["pk"]) > 0) continue;

                        string name = r["name"].ToString();
                        fks.TryGetValue(name, out string refTable);
                        list.Add(new TargetColumnInfo
                        {
                            Name = name,
                            Type = r["type"].ToString(),
                            IsNotNull = Convert.ToInt32(r["notnull"]) > 0,
                            ReferencedTable = refTable
                        });
                    }
                }
            }
            return list;
        }

        /// <summary>
        /// Выполняет построчный перенос данных в SQLite внутри одной транзакции.
        /// </summary>
        public ImportSummary ImportRows(string path, string source, string table, Dictionary<string, string> map, string uniqueCol = null, bool autoCreate = true)
        {
            var summary = new ImportSummary();
            if (map == null || map.Count == 0) return summary;

            var meta = GetEditableTargetColumns(table).ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
            var cols = map.Keys.ToList();

            // Определяем набор полей для проверки дубликатов (ключевое поле или вся строка целиком)
            var chkCols = !string.IsNullOrWhiteSpace(uniqueCol) && cols.Contains(uniqueCol) ? new List<string> { uniqueCol } : cols;
            string safe = table.Replace("]", "]]");

            // SQL-запрос проверки существования дубликата без учета регистра и лишних пробелов
            string where = string.Join(" AND ", chkCols.Select((c, i) =>
                $"([{c.Replace("]", "]]")}] IS @c{i} OR LOWER(TRIM(CAST([{c.Replace("]", "]]")}] AS TEXT))) = LOWER(TRIM(CAST(@c{i} AS TEXT))))"));
            string checkSql = $"SELECT 1 FROM [{safe}] WHERE {where} LIMIT 1;";

            // SQL-запрос вставки новой записи (поле Id не указывается — заполняется базой автоматически)
            string insertSql = $"INSERT INTO [{safe}] ({string.Join(", ", cols.Select(c => $"[{c.Replace("]", "]]")}]"))}) VALUES ({string.Join(", ", cols.Select((_, i) => $"@p{i}"))});";

            // Кэш найденных ID справочников на время текущей загрузки
            var cache = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

            using (var srcConn = new OleDbConnection(OleDbSourceReader.GetConnectionString(path)))
            using (var dbConn = new SQLiteConnection(_sqliteConnStr))
            {
                srcConn.Open();
                dbConn.Open();

                // Включаем контроль целостности внешних ключей SQLite
                using (var pragma = new SQLiteCommand("PRAGMA foreign_keys = ON;", dbConn)) pragma.ExecuteNonQuery();

                using (var srcCmd = new OleDbCommand($"SELECT * FROM [{source}]", srcConn))
                using (var r = srcCmd.ExecuteReader())
                using (var tx = dbConn.BeginTransaction())
                using (var chkCmd = new SQLiteCommand(checkSql, dbConn, tx))
                using (var insCmd = new SQLiteCommand(insertSql, dbConn, tx))
                {
                    while (r.Read())
                    {
                        var row = new Dictionary<string, object>();
                        bool empty = true, missingRef = false;

                        foreach (var col in cols)
                        {
                            string txt = r[map[col]] == DBNull.Value ? null : r[map[col]]?.ToString().Trim();
                            if (!string.IsNullOrWhiteSpace(txt)) empty = false;

                            // Если поле ссылается на справочник — находим или создаем соответствующий Id
                            if (meta.TryGetValue(col, out var m) && !string.IsNullOrEmpty(m.ReferencedTable))
                            {
                                if (string.IsNullOrWhiteSpace(txt))
                                {
                                    if (m.IsNotNull) { missingRef = true; summary.MissingReferences.Add($"{m.ReferencedTable}: <пусто>"); break; }
                                    row[col] = DBNull.Value;
                                }
                                else
                                {
                                    long? id = ResolveId(dbConn, tx, m.ReferencedTable, txt, autoCreate, cache);
                                    if (!id.HasValue) { missingRef = true; summary.MissingReferences.Add($"{m.ReferencedTable}: '{txt}'"); break; }
                                    row[col] = id.Value;
                                }
                            }
                            else
                            {
                                row[col] = ConvertVal(txt, m?.Type);
                            }
                        }

                        // Пропускаем пустые строки и строки с ненайденными обязательными ссылками
                        if (empty) continue;
                        if (missingRef) { summary.SkippedMissingRefCount++; continue; }

                        // Проверяем, нет ли уже такой записи в таблице
                        chkCmd.Parameters.Clear();
                        for (int i = 0; i < chkCols.Count; i++) chkCmd.Parameters.AddWithValue($"@c{i}", row[chkCols[i]]);
                        if (chkCmd.ExecuteScalar() != null) { summary.SkippedDuplicatesCount++; continue; }

                        // Добавляем уникальную запись в таблицу
                        insCmd.Parameters.Clear();
                        for (int i = 0; i < cols.Count; i++) insCmd.Parameters.AddWithValue($"@p{i}", row[cols[i]]);
                        insCmd.ExecuteNonQuery();
                        summary.ImportedCount++;
                    }

                    // Фиксируем транзакцию
                    tx.Commit();
                }
            }
            return summary;
        }

        /// <summary>
        /// Ищет Id записи в связанном справочнике по числу или тексту и при разрешении создает новую запись.
        /// </summary>
        private static long? ResolveId(SQLiteConnection conn, SQLiteTransaction tx, string refTable, string txt, bool autoCreate, Dictionary<string, long> cache)
        {
            string key = $"{refTable}|{txt}";
            if (cache.TryGetValue(key, out long cached)) return cached;
            string safe = refTable.Replace("]", "]]");
            // 1. Если в ячейке передан готовый числовой Id — проверяем его наличие в справочнике
            if (long.TryParse(txt, out long numId))
            {
                using (var cmd = new SQLiteCommand($"SELECT Id FROM [{safe}] WHERE Id = @id LIMIT 1;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", numId);
                    if (cmd.ExecuteScalar() != null) return cache[key] = numId;
                }
            }
            // 2. Ищем совпадение по текстовым колонкам справочника (ShortName, FullName, Name и т.д.)
            foreach (var col in LookupCols.TryGetValue(refTable, out var c) ? c : new[] { "Name" })
            {
                using (var cmd = new SQLiteCommand($"SELECT Id FROM [{safe}] WHERE LOWER(TRIM([{col}])) = LOWER(TRIM(@v)) LIMIT 1;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@v", txt);
                    var res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value) return cache[key] = Convert.ToInt64(res);
                }
            }
            // 3. Если запись не найдена и справочник поддерживает автосоздание — добавляем ее
            if (autoCreate && AutoCreatable.Contains(refTable))
            {
                using (var cmd = new SQLiteCommand($"INSERT INTO [{safe}] ([Name]) VALUES (@v); SELECT last_insert_rowid();", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@v", txt);
                    return cache[key] = Convert.ToInt64(cmd.ExecuteScalar());
                }
            }
            return null;
        }
        /// 
        /// Приводит текстовое значение из Excel к нужному типу SQLite (REAL, INTEGER или TEXT).
        /// 
        private static object ConvertVal(string txt, string type)
        {
            if (string.IsNullOrWhiteSpace(txt)) return DBNull.Value;
            string t = type?.ToUpperInvariant() ?? "";
            if (t.Contains("REAL") && double.TryParse(txt.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                return d;
            if (t.Contains("INT") && long.TryParse(txt, out long l))
                return l;
            return txt;
        }
    }
}