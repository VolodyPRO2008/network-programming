using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Practicals.Launcher
{
    class Program
    {
        // Корень практической работы: Launcher\bin\Debug\ -> три уровня вверх
        static readonly string Root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));

        class TaskInfo
        {
            public int Number;
            public string Title;
            public string Server;
            public string Client;
            public int Port;
            public string Hint;
        }

        static readonly TaskInfo[] Tasks =
        {
            new TaskInfo
            {
                Number = 1,
                Title = "Задание 1 - UDP-сервер цен на комплектующие",
                Server = @"Задание 1\Server\bin\Debug\Price.Task1.Server.exe",
                Client = @"Задание 1\Client\bin\Debug\Price.Task1.Client.exe",
                Port = 23000,
                Hint = "Один UDP-сервер обслуживает много клиентов. В окне клиента выберите пункт 2 и введите название детали."
            },
            new TaskInfo
            {
                Number = 2,
                Title = "Задание 2 - лимит запросов на клиента",
                Server = @"Задание 2\Server\bin\Debug\Price.Task2.Server.exe",
                Client = @"Задание 2\Client\bin\Debug\Price.Task2.Client.exe",
                Port = 23001,
                Hint = "В server.txt задан лимит 10 запросов в час. После исчерпания сервер отвечает отказом с паузой."
            },
            new TaskInfo
            {
                Number = 3,
                Title = "Задание 3 - лимит клиентов и отключение по неактивности",
                Server = @"Задание 3\Server\bin\Debug\Price.Task3.Server.exe",
                Client = @"Задание 3\Client\bin\Debug\Price.Task3.Client.exe",
                Port = 23002,
                Hint = "Сервер принимает не больше 5 клиентов и отключает молчащих дольше 10 минут. Запустите несколько клиентов."
            },
            new TaskInfo
            {
                Number = 4,
                Title = "Задание 4 - окна сервера и клиента",
                Server = @"Задание 4\Server\bin\Debug\Price.Task4.Server.exe",
                Client = @"Задание 4\Client\bin\Debug\Price.Task4.Client.exe",
                Port = 23003,
                Hint = "В окне сервера нажмите «Запустить сервер», в окне клиента — «Подключиться», затем «Узнать цену»."
            },
            new TaskInfo
            {
                Number = 5,
                Title = "Задание 5 - журнал работы сервера",
                Server = @"Задание 5\Server\bin\Debug\Price.Task5.Server.exe",
                Client = @"Задание 5\Client\bin\Debug\Price.Task5.Client.exe",
                Port = 23004,
                Hint = "Сервер ведёт журнал server_log.txt: подключения, запросы, время работы. Кнопка «Открыть журнал» покажет файл."
            }
        };

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Практическая работа - запуск сервера и клиента";

            if (args.Length > 0)
            {
                int number;
                if (!int.TryParse(args[0], out number))
                {
                    Console.WriteLine("Неверный номер задания: " + args[0]);
                    Pause();
                    return 2;
                }

                return RunTask(number) ? 0 : 1;
            }

            while (true)
            {
                ShowMenu();
                Console.Write("Выберите задание (0 - выход): ");

                string input = Console.ReadLine();
                if (input == null)
                {
                    return 0;
                }

                input = input.Trim();

                if (input == "0")
                {
                    return 0;
                }

                if (input.Length == 0)
                {
                    continue;
                }

                int number;
                if (!int.TryParse(input, out number))
                {
                    Console.WriteLine("Введите число от 0 до 5.");
                    Console.WriteLine();
                    continue;
                }

                RunTask(number);

                Console.WriteLine();
                Console.WriteLine("Нажмите Enter, чтобы вернуться в меню...");
                Console.ReadLine();
                Console.WriteLine();
            }
        }

        static void ShowMenu()
        {
            Console.WriteLine("==========================================================");
            Console.WriteLine("  Сетевое программирование - UDP: цены на комплектующие");
            Console.WriteLine("==========================================================");

            foreach (TaskInfo task in Tasks)
            {
                Console.WriteLine("  " + task.Number + ". " + task.Title + " (порт " + task.Port + ")");
            }

            Console.WriteLine("  0. Выход");
            Console.WriteLine("==========================================================");
        }

        static TaskInfo FindTask(int number)
        {
            foreach (TaskInfo task in Tasks)
            {
                if (task.Number == number)
                {
                    return task;
                }
            }

            return null;
        }

        static bool RunTask(int number)
        {
            TaskInfo task = FindTask(number);
            if (task == null)
            {
                Console.WriteLine("Задания с номером " + number + " нет. Допустимо 1..5.");
                return false;
            }

            string server = Path.Combine(Root, task.Server);
            string client = Path.Combine(Root, task.Client);

            if (!File.Exists(server) || !File.Exists(client))
            {
                Console.WriteLine("Файлы задания не найдены, собираю решение...");
                if (!Build())
                {
                    Console.WriteLine("Сборка не удалась.");
                    Pause();
                    return false;
                }
            }

            if (!File.Exists(server) || !File.Exists(client))
            {
                Console.WriteLine("После сборки файлы не найдены:");
                if (!File.Exists(server))
                {
                    Console.WriteLine("  " + server);
                }
                if (!File.Exists(client))
                {
                    Console.WriteLine("  " + client);
                }

                Pause();
                return false;
            }

            Console.WriteLine();
            Console.WriteLine("Задание " + task.Number + ": " + task.Title);
            Console.WriteLine("Порт: " + task.Port);
            Console.WriteLine();

            Console.WriteLine("Запускаю сервер...");
            if (!Start(server))
            {
                Pause();
                return false;
            }

            // Даём серверу время занять порт
            Thread.Sleep(1200);

            Console.WriteLine("Запускаю клиент...");
            if (!Start(client))
            {
                Pause();
                return false;
            }

            Console.WriteLine();
            if (!string.IsNullOrEmpty(task.Hint))
            {
                Console.WriteLine(task.Hint);
            }
            else
            {
                Console.WriteLine("Обмен начнётся после подключения клиента.");
            }

            return true;
        }

        static bool Start(string exe)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Не удалось запустить " + Path.GetFileName(exe) + ": " + ex.Message);
                return false;
            }
        }

        static bool Build()
        {
            string bat = Path.Combine(Root, "Build.bat");
            if (!File.Exists(bat))
            {
                Console.WriteLine("Не найден файл " + bat);
                return false;
            }

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
            psi.WorkingDirectory = Root;
            psi.UseShellExecute = false;

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                return process.ExitCode == 0;
            }
        }

        static void Pause()
        {
            Console.WriteLine();
            Console.WriteLine("Нажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}
