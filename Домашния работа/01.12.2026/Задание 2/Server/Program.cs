using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task2.Server
{
    // Задание 2. Сервер-ответчик: слышит broadcast-запрос и отвечает лично.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 2. Сервер-ответчик (broadcast), порт 7100";

            // Создаём UdpClient без привязки, чтобы успеть задать параметры сокета.
            UdpClient udp = new UdpClient();

            // ReuseAddress позволяет запустить несколько серверов на одном компьютере.
            udp.Client.SetSocketOption(
                SocketOptionLevel.Socket,
                SocketOptionName.ReuseAddress,
                true);

            // Привязываем сервер к порту 7100 на всех интерфейсах.
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 7100));

            Console.WriteLine("Сервер слушает порт 7100 и ждёт запрос «ГДЕ_СЕРВЕР?»...");
            Console.WriteLine("Для выхода нажмите Ctrl+C.");

            while (true)
            {
                // Адрес отправителя заполнит Receive.
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

                // Принимаем broadcast-датаграмму.
                byte[] data = udp.Receive(ref remote);
                string message = Encoding.UTF8.GetString(data).Trim();

                Console.WriteLine("Получен запрос от " + remote + ": " + message);

                if (message == "ГДЕ_СЕРВЕР?")
                {
                    // Отвечаем лично отправителю — это unicast-ответ.
                    byte[] answer = Encoding.UTF8.GetBytes("Я_СЕРВЕР");
                    udp.Send(answer, answer.Length, remote);

                    Console.WriteLine("Ответ «Я_СЕРВЕР» отправлен на " + remote);
                }
            }
        }
    }
}
