using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Udp.Task1.Receiver
{
    // Задание 1. Получатель (unicast): принимает одно сообщение и отвечает.
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "Задание 1. Получатель (unicast), порт 7000";

            // Создаём UdpClient и сразу привязываем его к порту 7000.
            UdpClient udp = new UdpClient(7000);

            Console.WriteLine("Сервер слушает порт 7000...");

            // Адрес отправителя заполнит сам метод Receive.
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

            // Ждём одну датаграмму и получаем данные вместе с адресом отправителя.
            byte[] data = udp.Receive(ref remote);
            string message = Encoding.UTF8.GetString(data);

            Console.WriteLine("Получено от " + remote + " → " + message);

            // Отправляем ответ обратно по адресу отправителя (тоже unicast).
            byte[] answer = Encoding.UTF8.GetBytes("Сообщение получено.");
            udp.Send(answer, answer.Length, remote);

            // Работа получателя на этом закончена.
            udp.Close();

            Console.WriteLine("Ответ отправлен. Нажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}
