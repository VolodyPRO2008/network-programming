using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Homeworks.Launcher
{
    class Program
    {
        // Корень папки «Домашния работа»: Launcher\bin\Debug\ -> три уровня вверх
        static readonly string Root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));

        class TaskInfo
        {
            public int Number;
            public string Title;
            public string Server;
            public string Client;
            public int Port;
            public string Hint;
            public string Extra;
            public string Prepare;
        }

        static readonly TaskInfo[] Tasks =
        {
            new TaskInfo
            {
                Number = 1,
                Title = "24.11.2026 - Задание 1: приветствие (окна)",
                Server = @"24.11.2026\Задание 1\Server\bin\Debug\Homework.Task1.Server.exe",
                Client = @"24.11.2026\Задание 1\Client\bin\Debug\Homework.Task1.Client.exe",
                Port = 20000,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться»."
            },
            new TaskInfo
            {
                Number = 2,
                Title = "24.11.2026 - Задание 2: дата и время (окна)",
                Server = @"24.11.2026\Задание 2\Server\bin\Debug\Homework.Task2.Server.exe",
                Client = @"24.11.2026\Задание 2\Client\bin\Debug\Homework.Task2.Client.exe",
                Port = 20001,
                Hint = "В окне сервера нажмите «Запустить», в окне клиента — «Подсоединиться» и выберите «дата» или «время»."
            },
            new TaskInfo
            {
                Number = 3,
                Title = "24.11.2026 - Задание 3: чат (окна)",
                Server = @"24.11.2026\Задание 3\Server\bin\Debug\Homework.Task3.Server.exe",
                Client = @"24.11.2026\Задание 3\Client\bin\Debug\Homework.Task3.Client.exe",
                Port = 20002,
                Hint = "Чат: в окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться»."
            },
            new TaskInfo
            {
                Number = 4,
                Title = "24.11.2026(1) - Задание 1: приветствие, синхронные сокеты",
                Server = @"24.11.2026(1)\Задание 1\Server\bin\Debug\Practical.Task1.Server.exe",
                Client = @"24.11.2026(1)\Задание 1\Client\bin\Debug\Practical.Task1.Client.exe",
                Port = 20000
            },
            new TaskInfo
            {
                Number = 5,
                Title = "24.11.2026(1) - Задание 2: дата и время, синхронные сокеты",
                Server = @"24.11.2026(1)\Задание 2\Server\bin\Debug\Practical.Task2.Server.exe",
                Client = @"24.11.2026(1)\Задание 2\Client\bin\Debug\Practical.Task2.Client.exe",
                Port = 20001
            },
            new TaskInfo
            {
                Number = 6,
                Title = "24.11.2026(1) - Задание 3: приветствие, асинхронные сокеты",
                Server = @"24.11.2026(1)\Задание 3\Server\bin\Debug\Practical.Task3.Server.exe",
                Client = @"24.11.2026(1)\Задание 3\Client\bin\Debug\Practical.Task3.Client.exe",
                Port = 20000
            },
            new TaskInfo
            {
                Number = 7,
                Title = "24.11.2026(1) - Задание 4: дата и время, асинхронные сокеты",
                Server = @"24.11.2026(1)\Задание 4\Server\bin\Debug\Practical.Task4.Server.exe",
                Client = @"24.11.2026(1)\Задание 4\Client\bin\Debug\Practical.Task4.Client.exe",
                Port = 20001
            },
            new TaskInfo
            {
                Number = 8,
                Title = "26.11.2026 - Задание 1: генератор цитат",
                Server = @"26.11.2026\Задание 1\Server\bin\Debug\Quotes.Task1.Server.exe",
                Client = @"26.11.2026\Задание 1\Client\bin\Debug\Quotes.Task1.Client.exe",
                Port = 21000,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 9,
                Title = "26.11.2026 - Задание 2: лимит цитат",
                Server = @"26.11.2026\Задание 2\Server\bin\Debug\Quotes.Task2.Server.exe",
                Client = @"26.11.2026\Задание 2\Client\bin\Debug\Quotes.Task2.Client.exe",
                Port = 21001,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 10,
                Title = "26.11.2026 - Задание 3: лимит клиентов",
                Server = @"26.11.2026\Задание 3\Server\bin\Debug\Quotes.Task3.Server.exe",
                Client = @"26.11.2026\Задание 3\Client\bin\Debug\Quotes.Task3.Client.exe",
                Port = 21002,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить цитату»."
            },
            new TaskInfo
            {
                Number = 11,
                Title = "26.11.2026 - Задание 4: вход по паролю",
                Server = @"26.11.2026\Задание 4\Server\bin\Debug\Quotes.Task4.Server.exe",
                Client = @"26.11.2026\Задание 4\Client\bin\Debug\Quotes.Task4.Client.exe",
                Port = 21003,
                Hint = "В окне сервера нажмите «Запустить». В окне клиента введите имя и пароль (student / 12345)."
            },
            new TaskInfo
            {
                Number = 12,
                Title = "27.11.2026 - Задание 1: курс валют",
                Server = @"27.11.2026\Задание 1\Server\bin\Debug\Currency.Task1.Server.exe",
                Client = @"27.11.2026\Задание 1\Client\bin\Debug\Currency.Task1.Client.exe",
                Port = 21100,
                Hint = "В окне сервера нажмите «Запустить», затем в окне клиента — «Подсоединиться» и «Получить курс»."
            },
            new TaskInfo
            {
                Number = 13,
                Title = "27.11.2026 - Задание 2: лимит запросов (пауза 60 секунд)",
                Server = @"27.11.2026\Задание 2\Server\bin\Debug\Currency.Task2.Server.exe",
                Client = @"27.11.2026\Задание 2\Client\bin\Debug\Currency.Task2.Client.exe",
                Port = 21101,
                Hint = "На сервере задайте лимит запросов. После его достижения соединение рвётся, повторно — через минуту."
            },
            new TaskInfo
            {
                Number = 14,
                Title = "27.11.2026 - Задание 3: лимит клиентов",
                Server = @"27.11.2026\Задание 3\Server\bin\Debug\Currency.Task3.Server.exe",
                Client = @"27.11.2026\Задание 3\Client\bin\Debug\Currency.Task3.Client.exe",
                Port = 21102,
                Hint = "На сервере задайте максимум клиентов и запустите несколько клиентов — новые получат отказ."
            },
            new TaskInfo
            {
                Number = 15,
                Title = "27.11.2026 - Задание 4: вход по логину и паролю",
                Server = @"27.11.2026\Задание 4\Server\bin\Debug\Currency.Task4.Server.exe",
                Client = @"27.11.2026\Задание 4\Client\bin\Debug\Currency.Task4.Client.exe",
                Port = 21103,
                Hint = "В окне сервера добавьте пользователей, нажмите «Запустить». В клиенте введите логин и пароль (student / 12345)."
            },
            new TaskInfo
            {
                Number = 16,
                Title = "01.12.2026 - Задание 1: UDP-эхо (unicast)",
                Server = @"01.12.2026\Задание 1\Receiver\bin\Debug\Udp.Task1.Receiver.exe",
                Client = @"01.12.2026\Задание 1\Sender\bin\Debug\Udp.Task1.Sender.exe",
                Port = 7000,
                Hint = "Получатель ждёт на порту 7000, отправитель шлёт «Привет!» на 127.0.0.1."
            },
            new TaskInfo
            {
                Number = 17,
                Title = "01.12.2026 - Задание 2: поиск сервера (broadcast)",
                Server = @"01.12.2026\Задание 2\Server\bin\Debug\Udp.Task2.Server.exe",
                Client = @"01.12.2026\Задание 2\Client\bin\Debug\Udp.Task2.Client.exe",
                Port = 7100,
                Hint = "Сервер слушает 7100, клиент «кричит» на 255.255.255.255 и ждёт ответ 3 секунды."
            },
            new TaskInfo
            {
                Number = 18,
                Title = "01.12.2026 - Задание 3: групповая рассылка (multicast)",
                Server = @"01.12.2026\Задание 3\Subscriber\bin\Debug\Udp.Task3.Subscriber.exe",
                Client = @"01.12.2026\Задание 3\Sender\bin\Debug\Udp.Task3.Sender.exe",
                Extra = @"01.12.2026\Задание 3\Spy\bin\Debug\Udp.Task3.Spy.exe",
                Port = 7200,
                Hint = "Получатель вступил в группу 239.1.1.1, отправитель шлёт каждые 2 секунды, «посторонний» ничего не получает."
            },
            new TaskInfo
            {
                Number = 19,
                Title = "3.12.2026 - Задание 1: HTTP-клиент на C++ (сокеты)",
                Server = @"3.12.2026\Задание 1\Client\bin\Debug\HttpClient.exe",
                Prepare = @"3.12.2026\Задание 1\Client\Build.bat",
                Port = 80,
                Hint = "Клиент подключится к example.com:80, отправит GET / и выведет статус-строку, заголовки и тело."
            },
            new TaskInfo
            {
                Number = 20,
                Title = "3.12.2026 - Задание 2: HTTP-сервер на C# (TcpListener)",
                Server = @"3.12.2026\Задание 2\Server\bin\Debug\Http.Task2.Server.exe",
                Port = 8080,
                Hint = "Сервер слушает http://localhost:8080: путь /hello вернёт 200 OK, любой другой - 404 Not Found."
            },
            new TaskInfo
            {
                Number = 21,
                Title = "07.12.2026 - Задание 1: письмо с HTML и вложением (SMTP)",
                Server = @"07.12.2026\Задание 1\Smtp\bin\Debug\Smtp.Task1.exe",
                Port = 587,
                Hint = "Заполните smtp.txt рядом с exe (сервер, логин, пароль, кому) или введите данные в консоли. Нужен пароль приложения."
            },
            new TaskInfo
            {
                Number = 22,
                Title = "08.12.2026 - Задание 1: игра в кости (random.org)",
                Server = @"08.12.2026\Задание 1\Dice\bin\Debug\Dice.Task1.exe",
                Port = 443,
                Hint = "Выберите режим и нажимайте «Бросить кости». Значения приходят с random.org; ключ API можно указать в randomorg.txt."
            },
            new TaskInfo
            {
                Number = 23,
                Title = "08.12.2026 - Задание 2: игра в кости с анимацией",
                Server = @"08.12.2026\Задание 2\Dice\bin\Debug\Dice.Task2.exe",
                Port = 443,
                Hint = "То же самое, но кости нарисованы и «крутятся» во время запроса к random.org."
            },
            new TaskInfo
            {
                Number = 24,
                Title = "08.12.2026 - Задание 3: поиск информации на сайте",
                Server = @"08.12.2026\Задание 3\Search\bin\Debug\Search.Task3.exe",
                Port = 80,
                Hint = "Укажите адрес сайта и текст: приложение обойдёт страницы и запишет совпадения в search_log.txt."
            },
            new TaskInfo
            {
                Number = 25,
                Title = "08.12.2026 - Задание 4: поиск с ограничением времени",
                Server = @"08.12.2026\Задание 4\Search\bin\Debug\Search.Task4.exe",
                Port = 80,
                Hint = "Задайте «Лимит, с»: по истечении времени поиск остановится, а найденное останется в журнале."
            },
            new TaskInfo
            {
                Number = 26,
                Title = "08.12.2026 - Задание 5: пауза и повторный запуск поиска",
                Server = @"08.12.2026\Задание 5\Search\bin\Debug\Search.Task5.exe",
                Port = 80,
                Hint = "Во время поиска доступны «Пауза»/«Продолжить» и «Начать заново»."
            },
            new TaskInfo
            {
                Number = 27,
                Title = "08.12.2026 - Задание 6: поиск с управлением потоками",
                Server = @"08.12.2026\Задание 6\Search\bin\Debug\Search.Task6.exe",
                Port = 80,
                Hint = "Меняйте «Потоков» прямо во время поиска: число рабочих потоков применяется сразу."
            },
            new TaskInfo
            {
                Number = 28,
                Title = "08.12.2026(1) - Задание 1: FTP-клиент для резервного копирования",
                Server = @"08.12.2026(1)\Задание 1\Ftp\bin\Debug\Ftp.Task1.exe",
                Port = 21,
                Hint = "Меню: 1 — список файлов, 2 — загрузить backup.txt, 3 — скачать test.txt, 4 — выход, 5 — удалить файл. Сервер и логин — в ftp.txt."
            }
        };

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Домашние работы - запуск сервера и клиента";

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
                    Console.WriteLine("Введите число от 0 до 28.");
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
                Console.WriteLine("Задания с номером " + number + " нет. Допустимо 1..28.");
                return false;
            }

            string server = Path.Combine(Root, task.Server);
            string client = string.IsNullOrEmpty(task.Client) ? null : Path.Combine(Root, task.Client);

            // Некоторые задания собираются не MSBuild, а своим скриптом (например, C++ через cl.exe).
            if (!string.IsNullOrEmpty(task.Prepare) && !File.Exists(server))
            {
                Console.WriteLine("Собираю " + Path.GetFileName(server) + "...");
                if (!RunScript(Path.Combine(Root, task.Prepare)))
                {
                    Console.WriteLine("Сборка не удалась.");
                    Pause();
                    return false;
                }
            }

            if (!File.Exists(server) || (client != null && !File.Exists(client)))
            {
                Console.WriteLine("Файлы задания не найдены, собираю решение...");
                if (!Build())
                {
                    Console.WriteLine("Сборка не удалась.");
                    Pause();
                    return false;
                }
            }

            if (!File.Exists(server) || (client != null && !File.Exists(client)))
            {
                Console.WriteLine("После сборки файлы не найдены:");
                if (!File.Exists(server))
                {
                    Console.WriteLine("  " + server);
                }
                if (client != null && !File.Exists(client))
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

            Console.WriteLine(client != null ? "Запускаю сервер..." : "Запускаю программу...");
            if (!Start(server))
            {
                Pause();
                return false;
            }

            // Даём серверу время занять порт
            Thread.Sleep(1200);

            if (client != null)
            {
                Console.WriteLine("Запускаю клиент...");
                if (!Start(client))
                {
                    Pause();
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(task.Extra))
            {
                // Третье приложение задания (например, «посторонний» в multicast).
                Thread.Sleep(800);
                Console.WriteLine("Запускаю " + Path.GetFileName(task.Extra) + "...");
                if (!Start(Path.Combine(Root, task.Extra)))
                {
                    Pause();
                    return false;
                }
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

        static bool RunScript(string bat)
        {
            if (!File.Exists(bat))
            {
                Console.WriteLine("Не найден файл " + bat);
                return false;
            }

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
            psi.WorkingDirectory = Path.GetDirectoryName(bat);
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
