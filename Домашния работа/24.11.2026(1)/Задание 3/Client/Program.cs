using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Practical.Task3.Client
{
    class Program
    {
        static ManualResetEvent done = new ManualResetEvent(false);

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 20000);

            Console.WriteLine("Асинхронное подключение к " + ep.Address + ":" + ep.Port + "...");
            socket.BeginConnect(ep, new AsyncCallback(MyConnectCallback), socket);

            done.WaitOne();
            socket.Close();

            Console.WriteLine("Нажмите Enter для выхода.");
            Console.ReadLine();
        }

        static void MyConnectCallback(IAsyncResult ia)
        {
            Socket socket = (Socket)ia.AsyncState;
            socket.EndConnect(ia);

            IPEndPoint ep = (IPEndPoint)socket.RemoteEndPoint;
            Console.WriteLine("Соединение установлено с " + ep.Address + ":" + ep.Port);

            byte[] greeting = Encoding.UTF8.GetBytes("Привет, сервер!");
            Console.WriteLine("Серверу отправлено: Привет, сервер!");
            socket.BeginSend(greeting, 0, greeting.Length, SocketFlags.None,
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
            IPEndPoint ep = (IPEndPoint)socket.RemoteEndPoint;
            Console.WriteLine("В " + DateTime.Now.ToString("HH:mm") + " от " + ep.Address + " получена строка: " + answer);

            socket.Shutdown(SocketShutdown.Both);
            socket.Close();
            done.Set();
        }
    }

    class StateObject
    {
        public Socket workSocket;
        public byte[] buffer = new byte[1024];
    }
}
