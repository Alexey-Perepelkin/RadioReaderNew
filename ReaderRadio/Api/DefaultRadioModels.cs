// Назначение: Хранение встроенного базового справочника соответствия кодов моделей радиостанций (VHF) их коммерческим названиям.
// Откуда берёт данные: Статический словарь стандартных моделей Motorola, ICOM и Comrade, зашитый в сборку.
// Куда передаёт данные: Передаёт словарь моделей в RadioModelCatalog для генерации начального radio_models.json и резервного поиска.

using System.Collections.Generic;

namespace ReaderRadio.Api
{
    public static class DefaultRadioModels
    {
        public static Dictionary<string, string> GetMap()
        {
            return new Dictionary<string, string>
            {
                { "H01JDC9JA2AN", "Motorola DP1400" },
                { "MDH01JDC9JA2AN", "Motorola DP1400" },

                { "H02JDC9JA2AN", "Motorola DP2400" },
                { "MDH02JDC9JA2AN", "Motorola DP2400" },
                { "H02JDC9VA1AN", "Motorola DP2400e" },
                { "MDH02JDC9VA1AN", "Motorola DP2400e" },

                { "H02JDH9JA2AN", "Motorola DP2600" },
                { "MDH02JDH9JA2AN", "Motorola DP2600" },
                { "H02JDH9VA1AN", "Motorola DP2600e" },
                { "MDH02JDH9VA1AN", "Motorola DP2600e" },

                { "H56JDC9RA1AN", "Motorola DP4400" },
                { "MDH56JDC9RA1AN", "Motorola DP4400" },
                { "H56JDC9VA1AN", "Motorola DP4400e" },
                { "MDH56JDC9VA1AN", "Motorola DP4400e" },

                { "H56JDH9RA1AN", "Motorola DP4600" },
                { "MDH56JDH9RA1AN", "Motorola DP4600" },
                { "H56JDH9VA1AN", "Motorola DP4600e" },
                { "MDH56JDH9VA1AN", "Motorola DP4600e" },

                { "H56JDN9RA1AN", "Motorola DP4800" },
                { "MDH56JDN9RA1AN", "Motorola DP4800" },
                { "H56JDN9VA1AN", "Motorola DP4800e" },
                { "MDH56JDN9VA1AN", "Motorola DP4800e" },

                { "H25KDC9AN3", "Motorola GP340" },
                { "MDH25KDC9AN3AE", "Motorola GP340" },
                { "H25KDF9AN5", "Motorola GP360" },
                { "MDH25KDF9AN5AE", "Motorola GP360" },
                { "H25KDH9AN6", "Motorola GP360" },
                { "MDH25KDH9AN6AE", "Motorola GP360" },
                { "H25KDN9AN8", "Motorola GP380" },
                { "MDH25KDN9AN8AE", "Motorola GP380" },

                { "M28JNC9RA1AN", "Motorola DM4400" },
                { "MDM28JNC9RA1AN", "Motorola DM4400" },
                { "M28JNC9VA1AN", "Motorola DM4400e" },
                { "MDM28JNC9VA1AN", "Motorola DM4400e" },

                { "M28JNN9RA1AN", "Motorola DM4600" },
                { "MDM28JNN9RA1AN", "Motorola DM4600" },
                { "M28JNN9VA1AN", "Motorola DM4600e" },
                { "MDM28JNN9VA1AN", "Motorola DM4600e" },

                { "M25KHF9AN5", "Motorola GM340" },
                { "MDM25KHF9AN5AE", "Motorola GM340" },
                { "M25KHN9AN8", "Motorola GM360" },
                { "MDM25KHN9AN8AE", "Motorola GM360" },

                { "IC-F3G", "ICOM IC-F3G" },
                { "R5", "Comrade R5" }
            };
        }
    }
}
