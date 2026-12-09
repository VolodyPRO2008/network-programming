using System;
using System.IO;
using System.Text;

namespace Module5.Search
{
    // Журнал поиска: совпадение пишется сразу, поэтому результаты
    // не теряются при остановке по времени или по кнопке.
    public class SearchLog
    {
        readonly object sync = new object();
        readonly string path;
        readonly UTF8Encoding encoding = new UTF8Encoding(false);

        public string Path
        {
            get { return path; }
        }

        public SearchLog(string path)
        {
            this.path = path;
        }

        public void Write(string text)
        {
            lock (sync)
            {
                File.AppendAllText(path, text + Environment.NewLine, encoding);
            }
        }

        public void WriteMatch(int number, SearchMatch match, string html)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine("=== Совпадение " + number + " ===");
            builder.AppendLine("URL: " + match.Url);
            builder.AppendLine("Фрагмент: " + match.Snippet);
            builder.AppendLine("--- Содержимое страницы (" + html.Length + " символов) ---");
            builder.AppendLine(html);
            builder.AppendLine("--- Конец страницы ---");

            lock (sync)
            {
                File.AppendAllText(path, builder.ToString(), encoding);
            }
        }
    }
}
