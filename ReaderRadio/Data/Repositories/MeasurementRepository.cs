using System;
using System.Data.SQLite;
using ReaderRadio.Models;

namespace ReaderRadio.Data.Repositories
{
    public class MeasurementRepository : BaseRepository
    {
        public MeasurementRepository(DatabaseContext context) : base(context) { }

        /// <summary>
        /// Сохраняет протокол замера параметров и обновляет дату последнего ТО (и статус, если брак) в карточке рации.
        /// </summary>
        public int AddMeasurement(RadioMeasurement m)
        {
            if (m == null) throw new ArgumentNullException(nameof(m));

            using (var conn = Context.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    using (var cmd = new SQLiteCommand(@"
                        INSERT INTO RadioMeasurements (
                            RadioId, MeasuredDate, BatterySerial, BatteryCapacityPercent,
                            TxPowerNominal, TxPowerHigh, FrequencyDeviationHz, TxThdPercent, ModInputSensitivityMv, MaxDeviationKhz,
                            RxSensitivityUv, RxAudioPowerV, RxAudioPowerW, SelectivityDb, RxThdPercent, SquelchThresholdUv,
                            StandbyCurrentMa, RxCurrentMa, TxCurrentHighA, LowBatteryAlarmV,
                            ChargerStatus, SpeakerMicStatus, IsPassed, Comment
                        ) VALUES (
                            @rid, @date, @batSn, @batCap,
                            @txNom, @txHigh, @freqDev, @txThd, @modSens, @maxDev,
                            @rxSens, @rxPwrV, @rxPwrW, @selDb, @rxThd, @sqlUv,
                            @stbyMa, @rxMa, @txA, @lowBat,
                            @chg, @mic, @passed, @comment
                        ); SELECT last_insert_rowid();", conn))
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

                    // Обновляем дату последнего ТО в карточке рации (и переводим в ремонт, если замер не пройден)
                    string radioSql = m.IsPassed
                        ? "UPDATE Radios SET LastMaintenanceDate = @date WHERE Id = @rid;"
                        : "UPDATE Radios SET LastMaintenanceDate = @date, Status = @repairStatus WHERE Id = @rid;";

                    using (var rCmd = new SQLiteCommand(radioSql, conn))
                    {
                        rCmd.Parameters.AddWithValue("@date", m.MeasuredDate.ToString("o"));
                        rCmd.Parameters.AddWithValue("@rid", m.RadioId);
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
