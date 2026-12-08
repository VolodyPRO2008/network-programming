using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task2.Client
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Что запросить?");
                Console.WriteLine("  1 - дата");
                Console.WriteLine("  2 - время");
                Console.WriteLine("  0 - выход");
                Console.Write("Ваш выбор: ");

                string choice = Console.ReadLine();
                if (choice == null || choice == "0")
                {
                    break;
                }

                string request;
                if (choice == "1")
                {
                    request = "дата";
                }
                else if (choice == "2")
                {
                    request = "время";
                }
                else
                {
                    Console.WriteLine("Неверный выбор. Повторите ввод.");
                    continue;
                }

                Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 20001);

                try
                {
                    socket.Connect(ep);
                    Console.WriteLine("Подключено к " + ep.Address + ":" + ep.Port);

                    socket.Send(Encoding.UTF8.GetBytes(request));
                    Console.WriteLine("Отправлен запрос: " + request);

                    byte[] buffer = new byte[1024];
                    int l = socket.Receive(buffer);
                    string answer = Encoding.UTF8.GetString(buffer, 0, l);
                    Console.WriteLine("Ответ сервера: " + answer);

                    socket.Shutdown(SocketShutdown.Both);
                }
                catch (SocketException ex)
                {
                    Console.WriteLine("Ошибка соединения: " + ex.Message);
                }
                finally
                {
                    socket.Close();
                }
            }

            Console.WriteLine("Работа завершена.");
        }
    }
}
