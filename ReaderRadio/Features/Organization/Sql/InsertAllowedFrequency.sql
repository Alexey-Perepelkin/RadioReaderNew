INSERT INTO AllowedFrequencies (EnterpriseId, Frequency, ChannelPurpose, PermitInfo) VALUES (@p1, @p2, @p3, @p4); 
SELECT last_insert_rowid();