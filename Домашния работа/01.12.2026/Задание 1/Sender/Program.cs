using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task1.Sender
{
    // Задание 1. Отправитель (unicast): шлёт сообщение и ждёт ответ.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 1. Отправитель (unicast)";

            // UdpClient без параметров: локальный порт выберется автоматически.
            UdpClient udp = new UdpClient();

            // Если сервер не ответит, Receive не будет ждать бесконечно.
            udp.Client.ReceiveTimeout = 5000;

            // Адрес получателя: этот компьютер, порт 7000.
            IPEndPoint server = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 7000);

            // Готовим данные для отправки.
            byte[] data = Encoding.UTF8.GetBytes("Привет!");

            // Отправляем датаграмму (для UDP соединение не устанавливается).
            udp.Send(data, data.Length, server);
            Console.WriteLine("Отправлено на " + server + ": Привет!");

            try
            {
                // Ждём ответ от получателя.
                IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                byte[] answer = udp.Receive(ref from);

                Console.WriteLine("Ответ сервера: " + Encoding.UTF8.GetString(answer));
            }
            catch (SocketException)
            {
                Console.WriteLine("Ответ не получен: сервер не отвечает.");
            }

            udp.Close();

            Console.WriteLine("Нажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}
