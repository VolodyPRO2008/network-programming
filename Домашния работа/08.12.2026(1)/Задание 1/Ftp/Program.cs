using System;
using System.IO;
using System.Net;
using System.Text;

namespace Module5.Ftp
{
    // Консольный FTP-клиент для резервного копирования.
    // Показывает список файлов, загружает backup.txt, скачивает test.txt
    // и (бонус) удаляет файл с сервера.
    class Program
    {
        static string ftpServer = "ftp://ftp.dlptest.com";
        static string ftpUser = "dlpuser";
        static string ftpPassword = "rNrKYTX9g7z3RgJRmxWu";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "FTP-клиент для резервного копирования";

            LoadSettings();

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("--- FTP Менеджер ---");
                Console.WriteLine("1. Список файлов");
                Console.WriteLine("2. Загрузить файл (backup.txt)");
                Console.WriteLine("3. Скачать файл (test.txt)");
                Console.WriteLine("4. Выход");
                Console.WriteLine("5. Удалить файл (backup.txt) - бонус");
                Console.Write("Выберите действие: ");

                string choice = Console.ReadLine();

                if (choice == null)
                {
                    return;
                }

                choice = choice.Trim();

                if (choice == "4")
                {
                    return;
                }

                try
                {
                    switch (choice)
                    {
                        case "1":
                            ShowFileList();
                            break;
                        case "2":
                            UploadFile();
                            break;
                        case "3":
                            DownloadFile();
                            break;
                        case "5":
                            DeleteFile();
                            break;
                        default:
                            Console.WriteLine("Неверный выбор.");
                            break;
                    }
                }
                catch (WebException ex)
                {
                    PrintWebError(ex);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[ОБЩАЯ ОШИБКА]: " + ex.Message);
                }
            }
        }

        // Настройки читаются из ftp.txt рядом с программой.
        static void LoadSettings()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ftp.txt");

            if (!File.Exists(path))
            {
                return;
            }

            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                string text = line.Trim();

                if (text.Length == 0 || text.StartsWith("#"))
                {
                    continue;
                }

                int split = text.IndexOf('=');

                if (split <= 0)
                {
                    continue;
                }

                string name = text.Substring(0, split).Trim().ToLowerInvariant();
                string value = text.Substring(split + 1).Trim();

                if (name == "server" && value.Length > 0)
                {
                    ftpServer = value;
                }
                else if (name == "user")
                {
                    ftpUser = value;
                }
                else if (name == "pass")
                {
                    ftpPassword = value;
                }
            }
        }

        // Папка для локальных файлов: рядом с программой, а если запись
        // туда запрещена (защищённые папки Windows), то во временной папке.
        static string LocalFolder()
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

        static FtpWebRequest CreateRequest(string url, string method)
        {
            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(url);
            request.Method = method;
            request.Credentials = new NetworkCredential(ftpUser, ftpPassword);
            request.UsePassive = true;    // обход NAT и файрволов
            request.UseBinary = true;
            request.KeepAlive = false;
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;

            return request;
        }

        static string RemotePath(string name)
        {
            return ftpServer.TrimEnd('/') + "/" + name;
        }

        // 1. Список файлов в корневой директории.
        static void ShowFileList()
        {
            FtpWebRequest request = CreateRequest(ftpServer.TrimEnd('/') + "/", WebRequestMethods.Ftp.ListDirectory);
            request.UseBinary = false;

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                Console.WriteLine("Файлы на сервере:");
                Console.WriteLine(reader.ReadToEnd());
                Console.WriteLine("Статус: " + response.StatusDescription.Trim());
            }
        }

        // 2. Загрузка локального backup.txt на сервер.
        static void UploadFile()
        {
            string localFile = Path.Combine(LocalFolder(), "backup.txt");
            File.WriteAllText(localFile, "Резервная копия создана: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));

            byte[] contents = File.ReadAllBytes(localFile);

            FtpWebRequest request = CreateRequest(RemotePath("backup.txt"), WebRequestMethods.Ftp.UploadFile);
            request.ContentLength = contents.Length;

            using (Stream stream = request.GetRequestStream())
            {
                stream.Write(contents, 0, contents.Length);
            }

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            {
                Console.WriteLine("Файл " + localFile + " (" + contents.Length + " байт) загружен.");
                Console.WriteLine("Статус: " + response.StatusDescription.Trim());
            }
        }

        // 3. Скачивание test.txt в локальный downloaded_test.txt.
        static void DownloadFile()
        {
            string localFile = Path.Combine(LocalFolder(), "downloaded_test.txt");

            FtpWebRequest request = CreateRequest(RemotePath("test.txt"), WebRequestMethods.Ftp.DownloadFile);

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (Stream responseStream = response.GetResponseStream())
            using (FileStream fileStream = File.Create(localFile))
            {
                responseStream.CopyTo(fileStream);
            }

            FileInfo info = new FileInfo(localFile);
            Console.WriteLine("Файл сохранён: " + localFile + " (" + info.Length + " байт).");
        }

        // 5. Бонус: удаление файла с сервера.
        static void DeleteFile()
        {
            Console.Write("Удалить backup.txt с сервера? (y/n): ");
            string answer = Console.ReadLine();

            if (answer == null || answer.Trim().ToLowerInvariant() != "y")
            {
                Console.WriteLine("Отменено.");
                return;
            }

            FtpWebRequest request = CreateRequest(RemotePath("backup.txt"), WebRequestMethods.Ftp.DeleteFile);

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            {
                Console.WriteLine("Файл удалён. Статус: " + response.StatusDescription.Trim());
            }
        }

        // Ошибки FTP: у WebException может быть ответ сервера с кодом.
        static void PrintWebError(WebException ex)
        {
            FtpWebResponse response = ex.Response as FtpWebResponse;

            if (response != null && !string.IsNullOrEmpty(response.StatusDescription))
            {
                Console.WriteLine("[ОШИБКА FTP]: " + response.StatusCode + " - " + response.StatusDescription.Trim());
            }
            else
            {
                Console.WriteLine("[СЕТЕВАЯ ОШИБКА]: " + ex.Message);
            }
        }
    }
}
