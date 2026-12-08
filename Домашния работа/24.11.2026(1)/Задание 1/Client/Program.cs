using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task1.Client
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // 1. Создаём TCP-сокет
            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            // 2. Адрес и порт сервера
            IPEndPoint ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 20000);
            Console.WriteLine("Подключение к " + ep.Address + ":" + ep.Port + "...");

            // 3. Подключаемся к серверу
            socket.Connect(ep);
            Console.WriteLine("Соединение установлено");

            // 4. Отправляем приветствие
            string greeting = "Привет, сервер!";
            socket.Send(Encoding.UTF8.GetBytes(greeting));
            Console.WriteLine("Серверу отправлено: " + greeting);

            // 5. Принимаем ответ
            byte[] buffer = new byte[1024];
            int l = socket.Receive(buffer);
            string answer = Encoding.UTF8.GetString(buffer, 0, l);
            Console.WriteLine("В " + DateTime.Now.ToString("HH:mm") + " от " + ep.Address + " получена строка: " + answer);

            // 6. Закрываем соединение
            socket.Shutdown(SocketShutdown.Both);
            socket.Close();

            Console.WriteLine("Соединение закрыто. Нажмите Enter для выхода.");
            Console.ReadLine();
        }
    }
}
