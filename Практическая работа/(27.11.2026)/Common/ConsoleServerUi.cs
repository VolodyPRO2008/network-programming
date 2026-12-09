using System;
using System.IO;
using System.Text;
using System.Threading;

namespace Practical.Price
{
    // Консольный интерфейс сервера (задания 1-3). Вся сеть — в PriceServer.
    public static class ConsoleServerUi
    {
        public static void Run(string title)
        {
            Console.OutputEncoding = Encoding.UTF8;

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server.txt");
            ServerSettings settings = ServerSettings.Load(path);
            Console.Title = title + " (порт " + settings.Port + ")";

            PriceServer server = new PriceServer(settings);
            server.Message += Print;
            server.ClientConnected += delegate(ClientInfo client)
            {
                Print("Подключился клиент " + client.Id + " (" + client.EndPoint + ").");
            };
            server.ClientDisconnected += delegate(ClientInfo client)
            {
                Print("Отключился клиент " + client.Id + ".");
            };

            Print("==========================================================");
            Print(title);
            Print("Порт: " + settings.Port + ". " + settings.LimitsText());
            Print("Детали: " + PartsText(settings));
            Print("==========================================================");
            Print("Команды: «статус», «клиенты», «стоп», «выход».");
            Print(string.Empty);

            try
            {
                server.Start();
            }
            catch (Exception ex)
            {
                Print("Не удалось запустить сервер: " + ex.Message);
                Print("Возможно, порт " + settings.Port + " уже занят другой программой.");
                return;
            }

            Thread.Sleep(200);

            while (true)
            {
                string line = Console.ReadLine();

                if (line == null)
                {
                    break;
                }

                line = line.Trim().ToLowerInvariant();

                if (line.Length == 0 || line == "статус")
                {
                    PrintStatus(server);
                    continue;
                }

                if (line == "клиенты")
                {
                    PrintClients(server);
                    continue;
                }

                if (line == "стоп" || line == "выход" || line == "exit" || line == "quit")
                {
                    break;
                }

                Print("Неизвестная команда. Доступно: статус, клиенты, стоп, выход.");
            }

            server.Stop();
        }

        static void PrintStatus(PriceServer server)
        {
            Print("Состояние: " + (server.IsRunning ? "работает" : "остановлен") +
                  ", клиентов: " + server.ClientCount + ".");
        }

        static void PrintClients(PriceServer server)
        {
            var clients = server.GetClients();

            if (clients.Count == 0)
            {
                Print("Подключённых клиентов нет.");
                return;
            }

            Print("Клиентов: " + clients.Count);

            foreach (ClientInfo client in clients)
            {
                Print("  " + client.Id + " | " + client.EndPoint +
                      " | подключён " + client.ConnectedAt.ToString("HH:mm:ss") +
                      " | активность " + client.LastActivity.ToString("HH:mm:ss") +
                      " | запросов " + client.TotalRequests);
            }
        }

        static string PartsText(ServerSettings settings)
        {
            StringBuilder builder = new StringBuilder();

            foreach (PartInfo part in settings.Parts)
            {
                if (builder.Length > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(part.Name);
            }

            return builder.ToString();
        }

        static void Print(string text)
        {
            Console.WriteLine(text);
        }
    }
}
