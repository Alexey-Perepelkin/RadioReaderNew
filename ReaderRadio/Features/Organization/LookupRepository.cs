using System;
using System.Collections.Generic;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>Компактный репозиторий справочников.</summary>
    public class LookupRepository : BaseRepository
    {
        public LookupRepository(DatabaseContext context) : base(context, "Organization") { }

        public int AddRadioModel(RadioModel m) => InsertFromSql("InsertRadioModel", m.Name, m.Manufacturer, m.DeviceType, m.FrequencyBand, m.Comment);

        public List<RadioModel> GetRadioModels() => QueryFromSql("GetRadioModels", r => new RadioModel
        {
            Id = Convert.ToInt32(r["Id"]),
            Name = r["Name"].ToString(),
            Manufacturer = r["Manufacturer"]?.ToString() ?? string.Empty,
            DeviceType = r["DeviceType"]?.ToString() ?? string.Empty,
            FrequencyBand = r["FrequencyBand"]?.ToString() ?? string.Empty,
            Comment = r["Comment"]?.ToString() ?? string.Empty
        });

        public int AddService(Service s) => InsertFromSql("InsertService", s.Name, s.Comment);
        public int AddEnterprise(Enterprise e) => InsertFromSql("InsertEnterprise", e.ShortName, e.FullName, e.ServiceId, e.Comment);
        public int AddOwner(Owner o) => InsertFromSql("InsertOwner", o.EnterpriseId, o.DepartmentId, o.StationId, o.Comment);
        public int AddEmployee(Employee emp) => InsertFromSql("InsertEmployee", emp.FullName, emp.BadgeNumber, emp.PositionId, emp.OwnerId, emp.MobilePhone, emp.RailwayPhone, emp.Comment);
        public int AddAllowedFrequency(AllowedFrequency af) => InsertFromSql("InsertAllowedFrequency", af.EnterpriseId, af.Frequency, af.ChannelPurpose, af.PermitInfo);

        public List<double> GetAllowedFrequenciesByEnterprise(int enterpriseId) =>
            QueryFromSql("GetAllowedFrequenciesByEnterprise", r => Convert.ToDouble(r["Frequency"]), new SQLiteParameter("@entId", enterpriseId));

        private int InsertFromSql(string sqlName, params object[] values)
        {
            string sql = SqlQueryLoader.Load(FeatureName, sqlName);
            using (var conn = Context.CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                for (int i = 0; i < values.Length; i++)
                    cmd.Parameters.AddWithValue($"@p{i + 1}", values[i] ?? DBNull.Value);

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
    }
}
