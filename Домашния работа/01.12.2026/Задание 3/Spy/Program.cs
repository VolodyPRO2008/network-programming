using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task3.Spy
{
    // Задание 3. «Посторонний»: слушает порт, но в группу не вступает.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 3. Посторонний (без вступления в группу)";

            UdpClient udp = new UdpClient();

            // Привязываемся так же, как получатель...
            udp.Client.SetSocketOption(
                SocketOptionLevel.Socket,
                SocketOptionName.ReuseAddress,
                true);

            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 7200));

            // ...но JoinMulticastGroup НЕ вызываем, поэтому пакеты группы не придут.
            udp.Client.ReceiveTimeout = 1000;

            Console.WriteLine("Ожидаю... (в группу 239.1.1.1 не вступаю)");

            while (true)
            {
                try
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udp.Receive(ref remote);

                    Console.WriteLine("[Spy] неожиданно получено от " + remote
                                      + ": " + Encoding.UTF8.GetString(data));
                }
                catch (SocketException)
                {
                }
            }
        }
    }
}
