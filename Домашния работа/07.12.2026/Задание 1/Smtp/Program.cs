using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace Smtp.Task1
{
    // Практическое задание: отправка форматированного письма с вложением.
    // SMTP работает поверх TCP; для современных серверов используется порт 587 и SSL.
    class Program
    {
        // Значения по умолчанию. Логин, пароль и получателя можно вписать
        // здесь, в файле smtp.txt рядом с exe или ввести в консоли при запуске.
        static string smtpServer = "smtp.yandex.ru";
        static int smtpPort = 587;
        static bool smtpSsl = true;
        static string senderEmail = "";
        static string senderPassword = "";
        static string recipientEmail = "";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание. Отправка письма по SMTP";

            LoadSettings();

            if (senderEmail.Length == 0)
            {
                senderEmail = Ask("Логин (адрес отправителя): ", "");
            }

            if (senderPassword.Length == 0)
            {
                senderPassword = AskPassword("Пароль отправителя: ");
            }

            if (recipientEmail.Length == 0)
            {
                recipientEmail = Ask("Адрес получателя: ", "");
            }

            if (senderEmail.Length == 0 || senderPassword.Length == 0 || recipientEmail.Length == 0)
            {
                Console.WriteLine();
                Console.WriteLine("Не заданы логин, пароль или получатель.");
                Console.WriteLine("Заполните smtp.txt рядом с программой или введите данные при запуске.");
                Pause();
                return;
            }

            // 1. Программно создаём текстовый файл для вложения.
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "report.txt");
            File.WriteAllText(filePath, "Этот файл создан программно в рамках задания по SMTP.");

            // 2. Настраиваем SMTP-клиент: сервер, порт 587, SSL и учётные данные.
            SmtpClient client = new SmtpClient(smtpServer, smtpPort);
            client.EnableSsl = smtpSsl;
            client.Credentials = new NetworkCredential(senderEmail, senderPassword);
            client.Timeout = 30000;

            // 3. Формируем письмо с HTML-телом.
            MailMessage message = new MailMessage();
            message.From = new MailAddress(senderEmail, "Студент");
            message.To.Add(new MailAddress(recipientEmail));
            message.Subject = "Практическая работа по SMTP";
            message.SubjectEncoding = Encoding.UTF8;
            message.BodyEncoding = Encoding.UTF8;

            message.Body = @"
                <h2>Привет!</h2>
                <p>Это письмо отправлено из C# приложения.</p>
                <p>Мои навыки:</p>
                <ul>
                    <li>Работа с SmtpClient</li>
                    <li>HTML-верстка в письме</li>
                    <li>Отправка вложений</li>
                </ul>";

            // Тело письма — HTML-разметка.
            message.IsBodyHtml = true;

            // 4. Прикрепляем созданный файл.
            Attachment attachment = new Attachment(filePath);
            message.Attachments.Add(attachment);

            Console.WriteLine();
            Console.WriteLine("Сервер: " + smtpServer + ":" + smtpPort + " (SSL: " + (smtpSsl ? "да" : "нет") + ")");
            Console.WriteLine("От: " + senderEmail);
            Console.WriteLine("Кому: " + recipientEmail);
            Console.WriteLine("Тема: " + message.Subject);
            Console.WriteLine("Вложение: " + filePath);
            Console.WriteLine();
            Console.WriteLine("Отправка...");

            bool sent = false;

            // 5. Отправка с обработкой ошибок.
            try
            {
                client.Send(message);
                sent = true;
                Console.WriteLine("Письмо успешно отправлено!");
            }
            catch (SmtpException ex)
            {
                Console.WriteLine("Ошибка SMTP: " + ex.Message);

                if (ex.InnerException != null)
                {
                    Console.WriteLine("Подробности: " + ex.InnerException.Message);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при отправке: " + ex.Message);
            }
            finally
            {
                // Обязательно освобождаем ресурсы: вложение и письмо.
                attachment.Dispose();
                message.Dispose();
                client.Dispose();
            }

            Environment.ExitCode = sent ? 0 : 1;
            Pause();
        }

        // Читает smtp.txt рядом с программой (если файл есть).
        static void LoadSettings()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "smtp.txt");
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

                string key = text.Substring(0, split).Trim().ToLowerInvariant();
                string value = text.Substring(split + 1).Trim();

                if (key == "server" && value.Length > 0)
                {
                    smtpServer = value;
                }
                else if (key == "port")
                {
                    int parsed;
                    if (int.TryParse(value, out parsed) && parsed > 0 && parsed <= 65535)
                    {
                        smtpPort = parsed;
                    }
                }
                else if (key == "ssl")
                {
                    smtpSsl = value.Equals("true", StringComparison.OrdinalIgnoreCase)
                              || value == "1"
                              || value.Equals("да", StringComparison.OrdinalIgnoreCase);
                }
                else if (key == "login" && value.Length > 0)
                {
                    senderEmail = value;
                }
                else if (key == "password" && value.Length > 0)
                {
                    senderPassword = value;
                }
                else if (key == "to" && value.Length > 0)
                {
                    recipientEmail = value;
                }
            }
        }

        static string Ask(string prompt, string defaultValue)
        {
            Console.Write(prompt);
            string text = Console.ReadLine();

            if (text == null)
            {
                return defaultValue;
            }

            text = text.Trim();
            return text.Length == 0 ? defaultValue : text;
        }

        // Ввод пароля звёздочками (при перенаправленном вводе читаем строку).
        static string AskPassword(string prompt)
        {
            Console.Write(prompt);

            if (Console.IsInputRedirected)
            {
                string line = Console.ReadLine();
                return line == null ? "" : line.Trim();
            }

            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
            }

            return password;
        }

        static void Pause()
        {
            Console.WriteLine();
            Console.WriteLine("Нажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}
