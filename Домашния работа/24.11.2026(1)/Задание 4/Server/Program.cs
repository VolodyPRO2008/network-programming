using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task4.Server
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(IPAddress.Any, 20001));
            socket.Listen(10);

            Console.WriteLine("Асинхронный сервер даты и времени запущен на порту 20001.");
            Console.WriteLine("Ожидание запросов. Нажмите Enter для выхода.");

            socket.BeginAccept(new AsyncCallback(MyAcceptCallback), socket);
            Console.ReadLine();

            socket.Close();
        }

        static void MyAcceptCallback(IAsyncResult ia)
        {
            Socket socket = (Socket)ia.AsyncState;
            Socket ns = socket.EndAccept(ia);
            IPEndPoint clientEP = (IPEndPoint)ns.RemoteEndPoint;
            Console.WriteLine("Клиент подключён: " + clientEP.Address);

            socket.BeginAccept(new AsyncCallback(MyAcceptCallback), socket);

            StateObject state = new StateObject();
            state.workSocket = ns;
            state.clientEP = clientEP;
            ns.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                new AsyncCallback(MyReceiveCallback), state);
        }

        static void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket ns = state.workSocket;
            int l = ns.EndReceive(ia);

            string request = Encoding.UTF8.GetString(state.buffer, 0, l).Trim().ToLowerInvariant();

            string answer;
            if (request == "дата")
            {
                answer = DateTime.Now.ToLongDateString();
            }
            else if (request == "время")
            {
                answer = DateTime.Now.ToLongTimeString();
            }
            else
            {
                answer = "Неизвестный запрос. Ожидалось \"дата\" или \"время\".";
            }

            Console.WriteLine("Запрос от " + state.clientEP.Address + ": " + request);
            Console.WriteLine("Отправлено: " + answer);

            byte[] data = Encoding.UTF8.GetBytes(answer);
            ns.BeginSend(data, 0, data.Length, SocketFlags.None,
                new AsyncCallback(MySendCallback), state);
        }

        static void MySendCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket ns = state.workSocket;

            ns.EndSend(ia);
            ns.Shutdown(SocketShutdown.Both);
            ns.Close();

            Console.WriteLine("Соединение закрыто.");
        }
    }

    class StateObject
    {
        public Socket workSocket;
        public IPEndPoint clientEP;
        public byte[] buffer = new byte[1024];
    }
}
