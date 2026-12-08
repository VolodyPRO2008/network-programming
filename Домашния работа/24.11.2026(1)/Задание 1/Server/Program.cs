using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task1.Server
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // 1. Создаём TCP-сокет
            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            // 2. Привязываем сокет к адресу и порту
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 20000);
            socket.Bind(ep);

            // 3. Переводим в режим ожидания клиента
            socket.Listen(1);
            Console.WriteLine("Сервер запущен на порту 20000. Ожидание клиента...");

            // 4. Принимаем подключение
            Socket ns = socket.Accept();
            IPEndPoint clientEP = (IPEndPoint)ns.RemoteEndPoint;
            Console.WriteLine("Клиент подключён: " + clientEP.Address);

            // 5. Принимаем приветствие
            byte[] buffer = new byte[1024];
            int l = ns.Receive(buffer);
            string message = Encoding.UTF8.GetString(buffer, 0, l);
            Console.WriteLine("В " + DateTime.Now.ToString("HH:mm") + " от " + clientEP.Address + " получена строка: " + message);

            // 6. Отправляем ответ
            string answer = "Привет, клиент!";
            ns.Send(Encoding.UTF8.GetBytes(answer));
            Console.WriteLine("Отправлено клиенту: " + answer);

            // 7. Закрываем сокеты
            ns.Shutdown(SocketShutdown.Both);
            ns.Close();
            socket.Close();

            Console.WriteLine("Соединение закрыто. Нажмите Enter для выхода.");
            Console.ReadLine();
        }
    }
}
