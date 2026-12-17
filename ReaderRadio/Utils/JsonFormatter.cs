using System;
using System.Text;

namespace ReaderRadio.Utils
{
    /// <summary>
    /// Утилита для красивого форматирования JSON (каждый параметр с новой строки с отступами).
    /// </summary>
    public static class JsonFormatter
    {
        public static string Format(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return string.Empty;

            var sb = new StringBuilder();
            int indent = 0;
            bool inQuotes = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];

                // Учитываем экранированные кавычки внутри текста
                if (ch == '"' && (i == 0 || json[i - 1] != '\\'))
                    inQuotes = !inQuotes;

                if (inQuotes)
                {
                    sb.Append(ch);
                    continue;
                }

                switch (ch)
                {
                    case '{':
                    case '[':
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                        break;

                    case '}':
                    case ']':
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                        break;

                    case ',':
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                        break;

                    case ':':
                        sb.Append(": ");
                        break;

                    default:
                        if (!char.IsWhiteSpace(ch))
                            sb.Append(ch);
                        break;
                }
            }

            return sb.ToString();
        }
    }
}
