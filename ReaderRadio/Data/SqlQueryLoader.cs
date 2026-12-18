using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ReaderRadio.Data
{
    /// <summary>Загружает SQL-запросы с диска (папка Features) или из встроенных ресурсов сборки.</summary>
    public static class SqlQueryLoader
    {
        public static string Load(string featureName, string queryName)
        {
            // 1. Сначала ищем файл рядом с .exe (папка Features/<featureName>/Sql/<queryName>.sql)
            string relativePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Features",
                featureName.Replace('.', Path.DirectorySeparatorChar),
                "Sql",
                queryName + ".sql");

            if (File.Exists(relativePath))
                return File.ReadAllText(relativePath);

            // 2. Если на диске нет — ищем во встроенных ресурсах сборки
            var assembly = Assembly.GetExecutingAssembly();
            string suffix = $".Features.{featureName}.Sql.{queryName}.sql";

            string resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

            if (resourceName != null)
            {
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                using (var reader = new StreamReader(stream))
                    return reader.ReadToEnd();
            }

            throw new FileNotFoundException($"SQL-файл не найден ни на диске ({relativePath}), ни в ресурсах сборки.");
        }
    }
}
