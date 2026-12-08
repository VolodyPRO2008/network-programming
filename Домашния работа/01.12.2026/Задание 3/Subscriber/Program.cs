using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task3.Subscriber
{
    // Задание 3. Получатель multicast: вступает в группу и принимает сообщения.
    class Program
    {
        static volatile bool stop;

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 3. Получатель (multicast)";

            UdpClient udp = new UdpClient();

            // ReuseAddress: несколько получателей могут слушать один порт.
            udp.Client.SetSocketOption(
                SocketOptionLevel.Socket,
                SocketOptionName.ReuseAddress,
                true);

            // Сначала привязываемся к порту 7200...
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 7200));

            IPAddress group = IPAddress.Parse("239.1.1.1");

            // ...и только потом вступаем в группу — без этого пакеты не придут.
            udp.JoinMulticastGroup(group);

            // Таймаут приёма позволяет периодически проверять флаг остановки.
            udp.Client.ReceiveTimeout = 1000;

            Console.WriteLine("Вступили в группу " + group + ":7200. Ожидание...");
            Console.WriteLine("Для выхода нажмите Ctrl+C.");

            Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e)
            {
                e.Cancel = true;
                stop = true;
            };

            try
            {
                while (!stop)
                {
                    try
                    {
                        // Адрес отправителя заполнит Receive.
                        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = udp.Receive(ref remote);

                        Console.WriteLine("[Multicast] " + Encoding.UTF8.GetString(data));
                    }
                    catch (SocketException)
                    {
                        // Таймаут приёма — просто проверяем, не пора ли выходить.
                    }
                }
            }
            finally
            {
                // Корректно покидаем группу при завершении.
                udp.DropMulticastGroup(group);
                udp.Close();

                Console.WriteLine("Вышли из группы " + group + ".");
            }
        }
    }
}
