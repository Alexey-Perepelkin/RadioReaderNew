-- Получение истории прошитых частот по Id радиостанции
SELECT * FROM RadioFrequencyHistory
WHERE RadioId = @rid
ORDER BY Id DESC;
