using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Http.Task2.Server
{
    // Задание 2. Минимальный HTTP-сервер на TcpListener.
    // HTTP — текстовый протокол: читаем строку запроса и формируем строку ответа.
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 2. HTTP-сервер, порт 8080";

            int port = 8080;
            if (args.Length > 0)
            {
                int parsed;
                if (int.TryParse(args[0], out parsed) && parsed > 0 && parsed <= 65535)
                {
                    port = parsed;
                }
            }

            // HTTP: TCP-сервер слушает порт 8080 на localhost.
            TcpListener listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();

            Console.WriteLine("HTTP server: http://localhost:" + port);
            Console.WriteLine("Маршруты: GET /hello - 200 OK, остальные пути - 404 Not Found.");
            Console.WriteLine("Соединение закрывается после каждого ответа. Выход - Ctrl+C.");
            Console.WriteLine();

            while (true)
            {
                TcpClient client;

                try
                {
                    // HTTP: принимаем TCP-подключение клиента.
                    client = await listener.AcceptTcpClientAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка приёма подключения: " + ex.Message);
                    break;
                }

                try
                {
                    await HandleClient(client);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка обработки клиента: " + ex.Message);
                }
                finally
                {
                    // HTTP: закрываем соединение (Connection: close).
                    client.Close();
                }
            }

            listener.Stop();
        }

        static async Task HandleClient(TcpClient client)
        {
            IPEndPoint remote = (IPEndPoint)client.Client.RemoteEndPoint;
            NetworkStream stream = client.GetStream();

            // HTTP: читаем запрос, пока не встретим \r\n\r\n — конец заголовков.
            StringBuilder builder = new StringBuilder();
            byte[] buffer = new byte[4096];

            while (builder.ToString().IndexOf("\r\n\r\n", StringComparison.Ordinal) < 0)
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (read == 0)
                {
                    break;
                }

                builder.Append(Encoding.ASCII.GetString(buffer, 0, read));
            }

            string request = builder.ToString();
            if (request.Length == 0)
            {
                Console.WriteLine("Клиент " + remote + " закрыл соединение, не прислав запрос.");
                return;
            }

            string[] lines = request.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            string requestLine = lines[0];

            // HTTP: первая строка запроса — request line, например "GET /hello HTTP/1.1".
            string[] parts = requestLine.Split(' ');

            string method = "";
            string path = "";

            if (parts.Length >= 3)
            {
                method = parts[0].ToUpperInvariant();
                path = parts[1];
            }
            else
            {
                Console.WriteLine("Некорректная строка запроса от " + remote + ": " + requestLine);
            }

            // HTTP: отбрасываем query string: "/hello?x=1" -> "/hello".
            int query = path.IndexOf('?');
            if (query >= 0)
            {
                path = path.Substring(0, query);
            }

            Console.WriteLine("Клиент " + remote + ": " + requestLine);

            string status;
            string body;

            if (method != "GET")
            {
                // HTTP: метод должен быть GET, иначе 405 Method Not Allowed.
                status = "HTTP/1.1 405 Method Not Allowed";
                body = "Method Not Allowed";
            }
            else if (path == "/hello")
            {
                // HTTP: нужный маршрут — 200 OK.
                status = "HTTP/1.1 200 OK";
                body = "Hello, HTTP!";
            }
            else
            {
                // HTTP: любой другой путь — 404 Not Found.
                status = "HTTP/1.1 404 Not Found";
                body = "Not Found";
            }

            byte[] bodyBytes = Encoding.UTF8.GetBytes(body);

            // HTTP: формируем ответ: статус-строка, заголовки, пустая строка, тело.
            string head =
                status + "\r\n" +                                              // HTTP: статус-строка
                "Content-Type: text/plain; charset=utf-8\r\n" +                // HTTP: тип тела
                "Content-Length: " + bodyBytes.Length + "\r\n" +               // HTTP: длина тела в байтах
                "Connection: close\r\n" +                                      // HTTP: закроем соединение
                "\r\n";                                                        // HTTP: конец заголовков

            byte[] headBytes = Encoding.ASCII.GetBytes(head);

            // HTTP: отправляем ответ клиенту.
            await stream.WriteAsync(headBytes, 0, headBytes.Length);
            await stream.WriteAsync(bodyBytes, 0, bodyBytes.Length);
            await stream.FlushAsync();

            Console.WriteLine("Ответ " + remote + ": " + status + " (" + bodyBytes.Length + " байт тела)");
        }
    }
}
