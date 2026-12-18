-- Вставка протокола замера параметров и возврат Id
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
);
SELECT last_insert_rowid();
