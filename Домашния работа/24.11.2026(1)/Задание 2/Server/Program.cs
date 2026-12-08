using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task2.Server
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(IPAddress.Any, 20001));
            socket.Listen(10);

            Console.WriteLine("Сервер даты и времени запущен на порту 20001.");
            Console.WriteLine("Ожидание запросов клиентов...");

            while (true)
            {
                Socket ns = socket.Accept();
                IPEndPoint clientEP = (IPEndPoint)ns.RemoteEndPoint;

                try
                {
                    byte[] buffer = new byte[1024];
                    int l = ns.Receive(buffer);
                    string request = Encoding.UTF8.GetString(buffer, 0, l).Trim().ToLowerInvariant();

                    string answer;
                    if (request == "дата")
                    {
                        answer = DateTime.Now.ToLongDateString();
                    }
                    else if (request == "время")
                    {
                        answer = DateTime.Now.ToLongTimeString();
                    }
                    else
                    {
                        answer = "Неизвестный запрос. Ожидалось \"дата\" или \"время\".";
                    }

                    Console.WriteLine("Запрос от " + clientEP.Address + ": " + request);
                    ns.Send(Encoding.UTF8.GetBytes(answer));
                    Console.WriteLine("Отправлено: " + answer);
                }
                catch (SocketException ex)
                {
                    Console.WriteLine("Ошибка обмена: " + ex.Message);
                }
                finally
                {
                    try
                    {
                        ns.Shutdown(SocketShutdown.Both);
                    }
                    catch (SocketException)
                    {
                    }

                    ns.Close();
                    Console.WriteLine("Соединение закрыто.");
                }
            }
        }
    }
}
