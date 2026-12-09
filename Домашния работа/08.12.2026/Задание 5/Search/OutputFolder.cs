using System;
using System.IO;

namespace Module5.Search
{
    // Папка для файлов результатов: рядом с программой, а если запись
    // туда запрещена (защищённые папки Windows), то во временной папке.
    public static class OutputFolder
    {
        public static string Resolve()
        {
            string appFolder = AppDomain.CurrentDomain.BaseDirectory;

            try
            {
                string probe = Path.Combine(appFolder, "write_test.tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return appFolder;
            }
            catch (Exception)
            {
                string fallback = Path.Combine(Path.GetTempPath(), "Сетевое программирование");
                Directory.CreateDirectory(fallback);
                return fallback;
            }
        }
    }
}
