using System;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    /// <summary>Репозиторий журнала замеров параметров и ТО.</summary>
    public class MeasurementRepository : BaseRepository
    {
        public MeasurementRepository(DatabaseContext context) : base(context, "Maintenance") { }

        /// <summary>Сохраняет протокол замера и обновляет дату ТО (и статус при браке) в карточке рации.</summary>
        public int AddMeasurement(RadioMeasurement m)
        {
            if (m == null) throw new ArgumentNullException(nameof(m));

            string sqlInsert = SqlQueryLoader.Load(FeatureName, "InsertMeasurement");
            string sqlUpdateRadio = SqlQueryLoader.Load(FeatureName, "UpdateRadioAfterMeasurement");

            using (var conn = Context.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    using (var cmd = new SQLiteCommand(sqlInsert, conn))
                    {
                        cmd.Parameters.AddWithValue("@rid", m.RadioId);
                        cmd.Parameters.AddWithValue("@date", m.MeasuredDate.ToString("o"));
                        cmd.Parameters.AddWithValue("@batSn", m.BatterySerial ?? string.Empty);
                        cmd.Parameters.AddWithValue("@batCap", m.BatteryCapacityPercent ?? string.Empty);
                        cmd.Parameters.AddWithValue("@txNom", m.TxPowerNominal ?? string.Empty);
                        cmd.Parameters.AddWithValue("@txHigh", m.TxPowerHigh ?? string.Empty);
                        cmd.Parameters.AddWithValue("@freqDev", m.FrequencyDeviationHz ?? string.Empty);
                        cmd.Parameters.AddWithValue("@txThd", m.TxThdPercent ?? string.Empty);
                        cmd.Parameters.AddWithValue("@modSens", m.ModInputSensitivityMv ?? string.Empty);
                        cmd.Parameters.AddWithValue("@maxDev", m.MaxDeviationKhz ?? string.Empty);
                        cmd.Parameters.AddWithValue("@rxSens", m.RxSensitivityUv ?? string.Empty);
                        cmd.Parameters.AddWithValue("@rxPwrV", m.RxAudioPowerV ?? string.Empty);
                        cmd.Parameters.AddWithValue("@rxPwrW", m.RxAudioPowerW ?? string.Empty);
                        cmd.Parameters.AddWithValue("@selDb", m.SelectivityDb ?? string.Empty);
                        cmd.Parameters.AddWithValue("@rxThd", m.RxThdPercent ?? string.Empty);
                        cmd.Parameters.AddWithValue("@sqlUv", m.SquelchThresholdUv ?? string.Empty);
                        cmd.Parameters.AddWithValue("@stbyMa", m.StandbyCurrentMa ?? string.Empty);
                        cmd.Parameters.AddWithValue("@rxMa", m.RxCurrentMa ?? string.Empty);
                        cmd.Parameters.AddWithValue("@txA", m.TxCurrentHighA ?? string.Empty);
                        cmd.Parameters.AddWithValue("@lowBat", m.LowBatteryAlarmV ?? string.Empty);
                        cmd.Parameters.AddWithValue("@chg", m.ChargerStatus ?? string.Empty);
                        cmd.Parameters.AddWithValue("@mic", m.SpeakerMicStatus ?? string.Empty);
                        cmd.Parameters.AddWithValue("@passed", m.IsPassed ? 1 : 0);
                        cmd.Parameters.AddWithValue("@comment", m.Comment ?? string.Empty);

                        m.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var rCmd = new SQLiteCommand(sqlUpdateRadio, conn))
                    {
                        rCmd.Parameters.AddWithValue("@date", m.MeasuredDate.ToString("o"));
                        rCmd.Parameters.AddWithValue("@rid", m.RadioId);
                        rCmd.Parameters.AddWithValue("@isPassed", m.IsPassed ? 1 : 0);
                        rCmd.Parameters.AddWithValue("@repairStatus", (int)RadioStatus.InRepair);
                        rCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return m.Id;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}
