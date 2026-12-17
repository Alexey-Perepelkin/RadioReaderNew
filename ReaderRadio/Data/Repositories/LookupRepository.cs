using System;
using System.Collections.Generic;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>
    /// Компактный репозиторий для работы со справочниками (модели, структура, персонал, разрешенные частоты).
    /// </summary>
    public class LookupRepository : BaseRepository
    {
        public LookupRepository(DatabaseContext context) : base(context) { }

        // --- Модели радиостанций ---
        public int AddRadioModel(RadioModel model) => ExecuteInsert(
            "INSERT INTO RadioModels (Name, Manufacturer, DeviceType, FrequencyBand, Comment) VALUES (@p1, @p2, @p3, @p4, @p5);",
            model.Name, model.Manufacturer, model.DeviceType, model.FrequencyBand, model.Comment);

        public List<RadioModel> GetRadioModels() => QueryList("SELECT * FROM RadioModels ORDER BY Name;", r => new RadioModel
        {
            Id = Convert.ToInt32(r["Id"]),
            Name = r["Name"].ToString(),
            Manufacturer = r["Manufacturer"]?.ToString() ?? string.Empty,
            DeviceType = r["DeviceType"]?.ToString() ?? string.Empty,
            FrequencyBand = r["FrequencyBand"]?.ToString() ?? string.Empty,
            Comment = r["Comment"]?.ToString() ?? string.Empty
        });

        // --- Службы и Предприятия ---
        public int AddService(Service s) => ExecuteInsert("INSERT INTO Services (Name, Comment) VALUES (@p1, @p2);", s.Name, s.Comment);

        public int AddEnterprise(Enterprise e) => ExecuteInsert(
            "INSERT INTO Enterprises (ShortName, FullName, ServiceId, Comment) VALUES (@p1, @p2, @p3, @p4);",
            e.ShortName, e.FullName, e.ServiceId, e.Comment);

        public int AddOwner(Owner o) => ExecuteInsert(
            "INSERT INTO Owners (EnterpriseId, DepartmentId, StationId, Comment) VALUES (@p1, @p2, @p3, @p4);",
            o.EnterpriseId, o.DepartmentId, o.StationId, o.Comment);

        // --- Сотрудники ---
        public int AddEmployee(Employee emp) => ExecuteInsert(
            "INSERT INTO Employees (FullName, BadgeNumber, PositionId, OwnerId, MobilePhone, RailwayPhone, Comment) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7);",
            emp.FullName, emp.BadgeNumber, emp.PositionId, emp.OwnerId, emp.MobilePhone, emp.RailwayPhone, emp.Comment);

        // --- Разрешенные частоты ---
        public int AddAllowedFrequency(AllowedFrequency af) => ExecuteInsert(
            "INSERT INTO AllowedFrequencies (EnterpriseId, Frequency, ChannelPurpose, PermitInfo) VALUES (@p1, @p2, @p3, @p4);",
            af.EnterpriseId, af.Frequency, af.ChannelPurpose, af.PermitInfo);

        public List<double> GetAllowedFrequenciesByEnterprise(int enterpriseId) => QueryList(
            $"SELECT Frequency FROM AllowedFrequencies WHERE EnterpriseId = {enterpriseId};",
            r => Convert.ToDouble(r["Frequency"]));

        // --- Внутренние хелперы (убирают дублирование кода) ---
        private int ExecuteInsert(string sql, params object[] values)
        {
            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(sql + " SELECT last_insert_rowid();", conn))
            {
                for (int i = 0; i < values.Length; i++)
                    cmd.Parameters.AddWithValue($"@p{i + 1}", values[i] ?? DBNull.Value);

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private List<T> QueryList<T>(string sql, Func<SQLiteDataReader, T> mapper)
        {
            var list = new List<T>();
            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) list.Add(mapper(r));
            }
            return list;
        }
    }
}
