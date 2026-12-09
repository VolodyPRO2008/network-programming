using System;
using System.IO;
using System.Text;

namespace Practical.Price
{
    // Консольный интерфейс клиента (задания 1-3). Вся сеть — в PriceClient.
    public static class ConsoleClientUi
    {
        public static void Run(string title, string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            ClientSettings settings = ClientSettings.Load(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "client.txt"));
            ClientSettings.ApplyArgs(settings, args);

            Console.Title = title + " - " + settings.ClientId;

            PriceClient client = new PriceClient(settings);
            client.Message += Print;
            client.Kicked += delegate
            {
                Print("Сервер отключил клиента. Подключитесь заново (пункт 3).");
            };

            Print("==========================================================");
            Print(title);
            Print("Сервер: " + settings.Host + ":" + settings.Port + ", клиент: " + settings.ClientId);
            Print("==========================================================");

            Reply connect = client.Connect();

            if (connect.Ok)
            {
                Print("Подключение выполнено.");
            }
            else
            {
                Print("Не удалось подключиться: " + connect.ErrorText() + ".");
                Print("Проверьте, что сервер запущен. Пункт 3 меню повторит подключение.");
            }

            while (true)
            {
                Print(string.Empty);
                Print("1 - список деталей");
                Print("2 - узнать цену");
                Print("3 - проверить связь / подключиться заново");
                Print("0 - отключиться и выйти");
                Console.Write("Выберите пункт: ");

                string line = Console.ReadLine();

                if (line == null)
                {
                    break;
                }

                line = line.Trim();

                if (line == "0")
                {
                    client.Disconnect();
                    Print("Клиент отключён.");
                    break;
                }

                if (line == "1")
                {
                    ShowList(client);
                    continue;
                }

                if (line == "2")
                {
                    AskPrice(client);
                    continue;
                }

                if (line == "3")
                {
                    Reconnect(client);
                    continue;
                }

                Print("Введите число от 0 до 3.");
            }
        }

        static void ShowList(PriceClient client)
        {
            if (!client.IsConnected)
            {
                Print("Сначала подключитесь (пункт 3).");
                return;
            }

            Reply reply = client.ListParts();

            if (!reply.Ok)
            {
                Print("Список не получен: " + reply.ErrorText() + ".");
                return;
            }

            Print("Деталей в прайсе: " + reply.Items.Count);

            foreach (PartInfo part in reply.Items)
            {
                Print("  " + part.Name + " - " + Money.Format(part.Price));
            }
        }

        static void AskPrice(PriceClient client)
        {
            if (!client.IsConnected)
            {
                Print("Сначала подключитесь (пункт 3).");
                return;
            }

            Console.Write("Название детали: ");
            string part = Console.ReadLine();

            if (part == null)
            {
                return;
            }

            part = part.Trim();

            if (part.Length == 0)
            {
                Print("Название не введено.");
                return;
            }

            Reply reply = client.GetPrice(part);

            if (reply.Kicked)
            {
                Print("Сервер отключил клиента: " + reply.Detail + ".");
                return;
            }

            if (reply.Ok)
            {
                decimal price = Money.Parse(reply.Value);
                Print("Цена на «" + reply.Detail + "»: " + Money.Format(price) + ".");
            }
            else
            {
                Print("Отказ: " + reply.ErrorText() + ".");
            }
        }

        static void Reconnect(PriceClient client)
        {
            if (client.IsConnected)
            {
                Reply ping = client.Ping();

                if (ping.Ok)
                {
                    Print("Связь с сервером есть (PONG).");
                }
                else
                {
                    Print("Сервер не ответил: " + ping.ErrorText() + ".");
                }

                return;
            }

            Reply connect = client.Connect();

            if (connect.Ok)
            {
                Print("Подключение выполнено.");
            }
            else
            {
                Print("Не удалось подключиться: " + connect.ErrorText() + ".");
            }
        }

        static void Print(string text)
        {
            Console.WriteLine(text);
        }
    }
}
