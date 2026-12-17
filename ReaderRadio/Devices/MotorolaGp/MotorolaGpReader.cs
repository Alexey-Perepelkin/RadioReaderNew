using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ReaderRadio.Models;

namespace ReaderRadio.Devices.MotorolaGp
{
    /// <summary>
    /// Драйвер считывания радиостанций Motorola GP340 по COM-порту.
    /// Преобразует сырые байты EEPROM в понятный объект ReadRadioResult со списком каналов.
    /// </summary>
    public class MotorolaGpReader : IRadioReader
    {
        public string ReaderName => "Motorola GP340 (COM / SBEP)";
        public string Manufacturer => "Motorola";

        public ReadRadioResult Read(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
                return ReadRadioResult.Fail("Не указан COM-порт для подключения.");

            var radio = new Gp340PortProtocol(portName.Trim().ToUpper());
            try
            {
                // 1. Открываем порт и устанавливаем связь по шине SBEP
                radio.Open();
                radio.InitSession();

                // 2. Считываем два блока по 64 байта (итого 128 байт) с заводской информацией (адреса 0x0180 и 0x01C0)
                byte[] id1 = radio.ReadExtBlock(0x0180, 0x40);
                byte[] id2 = radio.ReadExtBlock(0x01C0, 0x40);
                if (id1 == null || id2 == null)
                    return ReadRadioResult.Fail($"Нет ответа от GP340 на порту {portName}");

                byte[] idBuf = new byte[128];
                Array.Copy(id1, 0, idBuf, 0, 64);
                Array.Copy(id2, 0, idBuf, 64, 64);

                // По смещению 0x0E (14-й байт) лежат 10 символов серийного номера в кодировке ASCII
                string serial = Encoding.ASCII.GetString(idBuf, 0x0E, 10).Trim('\0', ' ');
                // По смещению 0x18 (24-й байт) лежат 10 символов номера модели (например, MDH25KDC9AN3)
                string model = Encoding.ASCII.GetString(idBuf, 0x18, 10).Trim('\0', ' ');

                if (string.IsNullOrEmpty(model)) model = "GP340";
                if (string.IsNullOrEmpty(serial)) serial = "Unknown";

                // 3. Считываем 4 блока по 64 байта (256 байт), где хранится таблица 16 каналов (адреса 0x0440..0x0500)
                var chList = new List<byte>();
                foreach (ushort addr in new ushort[] { 0x0440, 0x0480, 0x04C0, 0x0500 })
                {
                    byte[] blk = radio.ReadExtBlock(addr, 0x40);
                    if (blk == null)
                        return ReadRadioResult.Fail($"Сбой чтения блока памяти 0x{addr:X4}");

                    chList.AddRange(blk);
                }

                // 4. Расшифровываем байты в список каналов RX/TX и возвращаем результат
                var channels = ParseChannels(chList.ToArray());

                return new ReadRadioResult
                {
                    IsSuccess = true,
                    ModelName = model,
                    SerialNumber = serial,
                    Channels = channels
                };
            }
            catch (Exception ex)
            {
                return ReadRadioResult.Fail(ex.Message);
            }
            finally
            {
                // Гарантированно закрываем порт и снимаем питание, даже если в процессе чтения произошла ошибка
                radio.Close();
            }
        }

        /// <summary>
        /// Разбирает 256-байтный буфер каналов GP340 (максимум 16 каналов, шаг записи — 15 байт на канал).
        /// </summary>
        private List<RadioChannel> ParseChannels(byte[] cBuf)
        {
            var result = new List<RadioChannel>();

            for (int ch = 0; ch < 16; ch++)
            {
                // Начало частотных данных текущего канала: базовое смещение 0x0B + (номер канала * 15 байт)
                int pos = 0x0B + (ch * 15);
                if (pos - 1 >= cBuf.Length) break;

                // Извлекаем 14-битные коэффициенты синтезатора частот (маска 0x3F отсекает 2 старших служебных бита)
                ushort txRaw = (ushort)(((cBuf[pos] & 0x3F) << 8) | cBuf[pos + 1]);
                ushort rxRaw = (ushort)(((cBuf[pos + 2] & 0x3F) << 8) | cBuf[pos + 3]);

                // Если канал симплексный или в поле TX записан служебный флаг — дублируем частоту из RX
                if (txRaw < 6000 && rxRaw >= 6000)
                    txRaw = rxRaw;

                // Проверяем, что коэффициенты попадают в рабочий диапазон VHF (136–174 МГц)
                if (txRaw >= 6000 && txRaw <= 15000 && rxRaw >= 6000 && rxRaw <= 15000)
                {
                    // Формула расчета частоты VHF для Motorola GP: База 103.0 МГц + (Коэффициент * шаг 5 кГц)
                    double txMhz = Math.Round(103.0 + (txRaw * 0.005), 4);
                    double rxMhz = Math.Round(103.0 + (rxRaw * 0.005), 4);

                    // За 4 байта до частот лежат два 16-битных слова субтонов (CTCSS / PL) для передачи и приема
                    string txPl = ParsePlWord((ushort)((cBuf[pos - 4] << 8) | cBuf[pos - 3]));
                    string rxPl = ParsePlWord((ushort)((cBuf[pos - 2] << 8) | cBuf[pos - 1]));

                    // Формируем красивую строку субтона (если TX и RX совпадают — пишем одно число, иначе раздельно)
                    string squelch = string.Empty;
                    if (!string.IsNullOrEmpty(txPl) || !string.IsNullOrEmpty(rxPl))
                    {
                        squelch = txPl == rxPl ? txPl : $"TX:{txPl} RX:{rxPl}".Trim();
                    }

                    result.Add(new RadioChannel
                    {
                        ChannelNumber = (ch + 1).ToString(),
                        ChannelName = $"Канал {ch + 1}",
                        RxFrequency = rxMhz,
                        TxFrequency = txMhz,
                        SquelchCode = squelch
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// Декодирует 16-битное слово аналогового субтона (CTCSS) в частоту в Гц (например, "88.5").
        /// </summary>
        private string ParsePlWord(ushort word)
        {
            // Младшие 12 бит (0x0FFF) хранят частоту субтона в десятых долях Герца (например, 885 = 88.5 Гц)
            int tenths = word & 0x0FFF;

            // Старшие 4 бита (0xF000) не равны 0, если субтон активен; диапазон стандартных тонов: 60.0 – 260.0 Гц
            if ((word & 0xF000) != 0 && tenths >= 600 && tenths <= 2600)
            {
                return (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }
    }
}