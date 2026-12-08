using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task2.Client
{
    // Задание 2. Клиент-искатель: «кричит» на всю сеть и ждёт ответы.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 2. Клиент-искатель (broadcast)";

            // Обычный UdpClient, порт назначит система.
            UdpClient udp = new UdpClient();

            // Без этой строки отправка на 255.255.255.255 вызовет SocketException!
            udp.EnableBroadcast = true;

            // Ждём ответы не дольше 3 секунд: по таймауту Receive бросит SocketException.
            udp.Client.ReceiveTimeout = 3000;

            // IPAddress.Broadcast — это 255.255.255.255, все устройства в подсети.
            IPEndPoint broadcast = new IPEndPoint(IPAddress.Broadcast, 7100);

            byte[] data = Encoding.UTF8.GetBytes("ГДЕ_СЕРВЕР?");
            udp.Send(data, data.Length, broadcast);

            Console.WriteLine("Broadcast-запрос отправлен на " + broadcast);
            Console.WriteLine("Ждём ответы 3 секунды...");

            List<string> found = new List<string>();
            DateTime deadline = DateTime.Now.AddSeconds(3);

            try
            {
                while (DateTime.Now < deadline)
                {
                    // Адрес ответившего сервера заполнит Receive.
                    IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    byte[] answer = udp.Receive(ref from);
                    string text = Encoding.UTF8.GetString(answer).Trim();

                    if (text == "Я_СЕРВЕР")
                    {
                        found.Add(from.Address.ToString());
                        Console.WriteLine("Найден сервер по адресу " + from.Address + "!");
                    }
                }
            }
            catch (SocketException)
            {
                // Таймаут — нормальный способ закончить ожидание.
            }

            if (found.Count == 0)
            {
                Console.WriteLine("Сервер не найден.");
            }
            else
            {
                Console.WriteLine("Всего найдено серверов: " + found.Count);
            }

            udp.Close();

            Console.WriteLine("Нажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}
