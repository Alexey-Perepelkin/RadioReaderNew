-- Добавление записи в журнал истории частот
INSERT INTO RadioFrequencyHistory (RadioId, RecordedDate, ChannelsJson, Comment)
VALUES (@rid, @date, @json, @comment);
