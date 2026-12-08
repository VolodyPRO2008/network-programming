using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Sockets.Launcher
{
    class Program
    {
        // Корень решения: Launcher\bin\Debug\ -> три уровня вверх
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
                Title = "Практическое 1 - приветствие, синхронные сокеты",
                Server = @"Практическое задание\Задание 1\Server\bin\Debug\Practical.Task1.Server.exe",
                Client = @"Практическое задание\Задание 1\Client\bin\Debug\Practical.Task1.Client.exe",
                Port = 20000
            },
            new TaskInfo
            {
                Number = 2,
                Title = "Практическое 2 - дата и время, синхронные сокеты",
                Server = @"Практическое задание\Задание 2\Server\bin\Debug\Practical.Task2.Server.exe",
                Client = @"Практическое задание\Задание 2\Client\bin\Debug\Practical.Task2.Client.exe",
                Port = 20001
            },
            new TaskInfo
            {
                Number = 3,
                Title = "Практическое 3 - приветствие, асинхронные сокеты",
                Server = @"Практическое задание\Задание 3\Server\bin\Debug\Practical.Task3.Server.exe",
                Client = @"Практическое задание\Задание 3\Client\bin\Debug\Practical.Task3.Client.exe",
                Port = 20000
            },
            new TaskInfo
            {
                Number = 4,
                Title = "Практическое 4 - дата и время, асинхронные сокеты",
                Server = @"Практическое задание\Задание 4\Server\bin\Debug\Practical.Task4.Server.exe",
                Client = @"Практическое задание\Задание 4\Client\bin\Debug\Practical.Task4.Client.exe",
                Port = 20001
            },
            new TaskInfo
            {
                Number = 5,
                Title = "Домашнее 1 - окна: приветствие",
                Server = @"Домашнее задание\Задание 1\Server\bin\Debug\Homework.Task1.Server.exe",
                Client = @"Домашнее задание\Задание 1\Client\bin\Debug\Homework.Task1.Client.exe",
                Port = 20000
            },
            new TaskInfo
            {
                Number = 6,
                Title = "Домашнее 2 - окна: дата и время",
                Server = @"Домашнее задание\Задание 2\Server\bin\Debug\Homework.Task2.Server.exe",
                Client = @"Домашнее задание\Задание 2\Client\bin\Debug\Homework.Task2.Client.exe",
                Port = 20001
            },
            new TaskInfo
            {
                Number = 7,
                Title = "Домашнее 3 - окна: чат",
                Server = @"Домашнее задание\Задание 3\Server\bin\Debug\Homework.Task3.Server.exe",
                Client = @"Домашнее задание\Задание 3\Client\bin\Debug\Homework.Task3.Client.exe",
                Port = 20002,
                Hint = "Чат: в окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться»."
            },
            new TaskInfo
            {
                Number = 8,
                Title = "Модуль 3 - Задание 1: генератор цитат",
                Server = @"Модуль 3\Задание 1\Server\bin\Debug\Quotes.Task1.Server.exe",
                Client = @"Модуль 3\Задание 1\Client\bin\Debug\Quotes.Task1.Client.exe",
                Port = 21000,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 9,
                Title = "Модуль 3 - Задание 2: лимит цитат",
                Server = @"Модуль 3\Задание 2\Server\bin\Debug\Quotes.Task2.Server.exe",
                Client = @"Модуль 3\Задание 2\Client\bin\Debug\Quotes.Task2.Client.exe",
                Port = 21001,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 10,
                Title = "Модуль 3 - Задание 3: лимит клиентов",
                Server = @"Модуль 3\Задание 3\Server\bin\Debug\Quotes.Task3.Server.exe",
                Client = @"Модуль 3\Задание 3\Client\bin\Debug\Quotes.Task3.Client.exe",
                Port = 21002,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 11,
                Title = "Модуль 3 - Задание 4: вход по паролю",
                Server = @"Модуль 3\Задание 4\Server\bin\Debug\Quotes.Task4.Server.exe",
                Client = @"Модуль 3\Задание 4\Client\bin\Debug\Quotes.Task4.Client.exe",
                Port = 21003,
                Hint = "В окне сервера нажмите «Запустить». В окне клиента введите имя и пароль (student / 12345), нажмите «Подсоединиться»."
            }
        };

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Запуск заданий - сокеты";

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
                    Console.WriteLine("Введите число от 0 до 11.");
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
            Console.WriteLine("  Сетевое программирование - запуск сервера и клиента");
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
                Console.WriteLine("Задания с номером " + number + " нет. Допустимо 1..7.");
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
            else if (task.Port == 20001)
            {
                Console.WriteLine("В окне клиента выберите «дата» или «время».");
            }
            else
            {
                Console.WriteLine("Обмен начнётся автоматически.");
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
