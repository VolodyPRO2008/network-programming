using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Practical.Task4.Client
{
    class Program
    {
        static ManualResetEvent done = new ManualResetEvent(false);
        static string requestText;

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

                if (choice == "1")
                {
                    requestText = "дата";
                }
                else if (choice == "2")
                {
                    requestText = "время";
                }
                else
                {
                    Console.WriteLine("Неверный выбор. Повторите ввод.");
                    continue;
                }

                done.Reset();

                Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 20001);

                Console.WriteLine("Асинхронное подключение к " + ep.Address + ":" + ep.Port + "...");
                socket.BeginConnect(ep, new AsyncCallback(MyConnectCallback), socket);

                done.WaitOne();
                socket.Close();
            }

            Console.WriteLine("Работа завершена.");
        }

        static void MyConnectCallback(IAsyncResult ia)
        {
            Socket socket = (Socket)ia.AsyncState;
            socket.EndConnect(ia);

            IPEndPoint ep = (IPEndPoint)socket.RemoteEndPoint;
            Console.WriteLine("Подключено к " + ep.Address + ":" + ep.Port);

            byte[] data = Encoding.UTF8.GetBytes(requestText);
            Console.WriteLine("Отправлен запрос: " + requestText);
            socket.BeginSend(data, 0, data.Length, SocketFlags.None,
                new AsyncCallback(MySendCallback), socket);
        }

        static void MySendCallback(IAsyncResult ia)
        {
            Socket socket = (Socket)ia.AsyncState;
            socket.EndSend(ia);

            StateObject state = new StateObject();
            state.workSocket = socket;
            socket.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                new AsyncCallback(MyReceiveCallback), state);
        }

        static void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket socket = state.workSocket;
            int l = socket.EndReceive(ia);

            string answer = Encoding.UTF8.GetString(state.buffer, 0, l);
            Console.WriteLine("Ответ сервера: " + answer);

            done.Set();
        }
    }

    class StateObject
    {
        public Socket workSocket;
        public byte[] buffer = new byte[1024];
    }
}
