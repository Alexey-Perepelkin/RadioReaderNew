using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Вспомогательный класс для сериализации и десериализации объектов в JSON (UTF-8)
    /// без использования сторонних библиотек.
    /// </summary>
    public static class JsonHelper
    {
        /// <summary>
        /// Преобразует объект (например, список каналов) в JSON-строку.
        /// </summary>
        public static string Serialize<T>(T obj)
        {
            if (obj == null)
                return string.Empty;

            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, obj);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        /// <summary>
        /// Восстанавливает объект из JSON-строки.
        /// </summary>
        public static T Deserialize<T>(string json) where T : new()
        {
            if (string.IsNullOrWhiteSpace(json))
                return new T();

            try
            {
                var serializer = new DataContractJsonSerializer(typeof(T));
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (var ms = new MemoryStream(bytes))
                {
                    var result = serializer.ReadObject(ms);
                    return result != null ? (T)result : new T();
                }
            }
            catch
            {
                // Если строка повреждена, возвращаем пустой экземпляр, чтобы не уронить программу
                return new T();
            }
        }
    }
}
