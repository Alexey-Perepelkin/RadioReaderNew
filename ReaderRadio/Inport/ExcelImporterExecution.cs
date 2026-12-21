using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;

namespace ReaderRadio.Import
{
    /// <summary>
    /// Вторая часть класса ExcelImporter: построчный перенос данных в SQLite с проверкой дублей и подстановкой FK.
    /// </summary>
    /// <remarks>
    /// • Для чего нужен: Выполняет вставку данных в единой транзакции, находит ID связанных записей по тексту и пропускает дубликаты.
    /// • Откуда берёт данные: Получает таблицу строк из FileTableReader.cs и карту сопоставления колонок из ConsoleUI.
    /// • Куда передаёт данные: Записывает строки в SQLite и возвращает итоговый отчёт ImportSummary.
    /// </remarks>
    public partial class ExcelImporter
    {
        // По каким текстовым полям искать запись в справочнике (для остальных таблиц используется поле Name)
        private static readonly Dictionary<string, string[]> LookupCols = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Services"] = new[] { "ShortName", "FullName" },
            ["Enterprises"] = new[] { "ShortName", "FullName" },
            ["Employees"] = new[] { "FullName", "PersonnelNumber" },
            ["RadioModels"] = new[] { "ModelName", "ModelCode" },
            ["Radios"] = new[] { "SerialNumber", "InventoryNumber" },
            ["Invoices"] = new[] { "InvoiceNumber" }
        };

        // Простые справочники с полем Name, куда разрешено автоматически добавлять недостающие записи
        private static readonly HashSet<string> AutoCreatable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Departments", "Stations", "Positions", "Assemblies"
        };

        /// <summary>Выполняет построчный импорт в SQLite в единой транзакции с подстановкой FK и проверкой дублей.</summary>
        public ImportSummary ImportRows(string path, string source, string table, Dictionary<string, string> map, string uniqueCol = null, bool autoCreate = true)
        {
            var summary = new ImportSummary();
            if (map == null || map.Count == 0) return summary;

            var meta = GetEditableTargetColumns(table).ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
            var cols = map.Keys.ToList();
            var chkCols = !string.IsNullOrWhiteSpace(uniqueCol) && cols.Contains(uniqueCol) ? new List<string> { uniqueCol } : cols;

            string safe = table.Replace("]", "]]");
            string where = string.Join(" AND ", chkCols.Select((c, i) =>
                $"([{c.Replace("]", "]]")}] IS @c{i} OR LOWER(TRIM(CAST([{c.Replace("]", "]]")}] AS TEXT))) = LOWER(TRIM(CAST(@c{i} AS TEXT))))"));
            string checkSql = $"SELECT 1 FROM [{safe}] WHERE {where} LIMIT 1;";
            string insertSql = $"INSERT INTO [{safe}] ({string.Join(", ", cols.Select(c => $"[{c.Replace("]", "]]")}]"))}) VALUES ({string.Join(", ", cols.Select((_, i) => $"@p{i}"))});";
            var cache = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

            using (DataTable srcTable = FileTableReader.ReadToDataTable(path, source))
            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            using (var chkCmd = new SQLiteCommand(checkSql, conn, tx))
            using (var insCmd = new SQLiteCommand(insertSql, conn, tx))
            {
                foreach (DataRow r in srcTable.Rows)
                {
                    var row = new Dictionary<string, object>();
                    bool empty = true, missingRef = false;

                    foreach (var col in cols)
                    {
                        string txt = srcTable.Columns.Contains(map[col]) && r[map[col]] != DBNull.Value
                            ? r[map[col]]?.ToString().Trim()
                            : null;

                        if (!string.IsNullOrWhiteSpace(txt)) empty = false;

                        // Если столбец является внешним ключом (FK), находим или создаём ID в справочнике
                        if (meta.TryGetValue(col, out var m) && !string.IsNullOrEmpty(m.ReferencedTable))
                        {
                            if (string.IsNullOrWhiteSpace(txt))
                            {
                                if (m.IsNotNull) { missingRef = true; summary.MissingReferences.Add($"{m.ReferencedTable}: <пусто>"); break; }
                                row[col] = DBNull.Value;
                            }
                            else
                            {
                                long? id = ResolveId(conn, tx, m.ReferencedTable, txt, autoCreate, cache);
                                if (!id.HasValue) { missingRef = true; summary.MissingReferences.Add($"{m.ReferencedTable}: '{txt}'"); break; }
                                row[col] = id.Value;
                            }
                        }
                        else row[col] = ConvertVal(txt, m?.Type);
                    }

                    if (empty) continue;
                    if (missingRef) { summary.SkippedMissingRefCount++; continue; }

                    // Проверка на дубликат перед вставкой
                    chkCmd.Parameters.Clear();
                    for (int i = 0; i < chkCols.Count; i++) chkCmd.Parameters.AddWithValue($"@c{i}", row[chkCols[i]]);
                    if (chkCmd.ExecuteScalar() != null) { summary.SkippedDuplicatesCount++; continue; }

                    // Вставка новой строки
                    insCmd.Parameters.Clear();
                    for (int i = 0; i < cols.Count; i++) insCmd.Parameters.AddWithValue($"@p{i}", row[cols[i]]);
                    insCmd.ExecuteNonQuery();
                    summary.ImportedCount++;
                }
                tx.Commit();
            }
            return summary;
        }

        /// <summary>Ищет ID записи в связанном справочнике по числу или тексту; при необходимости создаёт новую запись.</summary>
        private static long? ResolveId(SQLiteConnection conn, SQLiteTransaction tx, string refTable, string txt, bool autoCreate, Dictionary<string, long> cache)
        {
            string key = $"{refTable}|{txt}";
            if (cache.TryGetValue(key, out long cached)) return cached;
            string safe = refTable.Replace("]", "]]");

            if (long.TryParse(txt, out long numId))
            {
                using (var cmd = new SQLiteCommand($"SELECT Id FROM [{safe}] WHERE Id = @id LIMIT 1;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", numId);
                    if (cmd.ExecuteScalar() != null) return cache[key] = numId;
                }
            }

            foreach (var col in LookupCols.TryGetValue(refTable, out var c) ? c : new[] { "Name" })
            {
                using (var cmd = new SQLiteCommand($"SELECT Id FROM [{safe}] WHERE LOWER(TRIM([{col}])) = LOWER(TRIM(@v)) LIMIT 1;", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@v", txt);
                    var res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value) return cache[key] = Convert.ToInt64(res);
                }
            }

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

        /// <summary>Приводит строковое значение ячейки к типу столбца SQLite (REAL, INTEGER или TEXT).</summary>
        private static object ConvertVal(string txt, string type)
        {
            if (string.IsNullOrWhiteSpace(txt)) return DBNull.Value;
            string t = type?.ToUpperInvariant() ?? "";
            if (t.Contains("REAL") && double.TryParse(txt.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d)) return d;
            if (t.Contains("INT") && long.TryParse(txt, out long l)) return l;
            return txt;
        }
    }
}
