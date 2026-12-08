using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Udp.Task3.Sender
{
    // Задание 3. Отправитель multicast: шлёт в группу каждые 2 секунды.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 3. Отправитель (multicast)";

            // Отправителю не нужно ни привязываться к порту, ни вступать в группу.
            UdpClient udp = new UdpClient();

            // Групповой адрес из диапазона 239.0.0.0/8 и порт 7200.
            IPAddress group = IPAddress.Parse("239.1.1.1");
            IPEndPoint groupEndPoint = new IPEndPoint(group, 7200);

            // TTL = 1: пакет не выходит за пределы локальной сети.
            udp.Client.SetSocketOption(
                SocketOptionLevel.IP,
                SocketOptionName.MulticastTimeToLive,
                1);

            Console.WriteLine("Отправляю в группу " + groupEndPoint + " каждые 2 секунды.");
            Console.WriteLine("Для выхода нажмите Ctrl+C.");

            int number = 0;

            while (true)
            {
                number++;
                string text = "Привет группе! Сообщение №" + number;
                byte[] data = Encoding.UTF8.GetBytes(text);

                // Отправляем одну датаграмму на групповой адрес.
                udp.Send(data, data.Length, groupEndPoint);

                Console.WriteLine("[Отправлено] " + text);

                Thread.Sleep(2000);
            }
        }
    }
}
