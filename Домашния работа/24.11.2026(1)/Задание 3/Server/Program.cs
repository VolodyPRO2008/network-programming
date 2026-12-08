using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Task3.Server
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(IPAddress.Any, 20000));
            socket.Listen(10);

            Console.WriteLine("Асинхронный сервер запущен на порту 20000.");
            Console.WriteLine("Ожидание клиентов. Нажмите Enter для выхода.");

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

            // снова ждём следующего клиента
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

            string message = Encoding.UTF8.GetString(state.buffer, 0, l);
            Console.WriteLine("В " + DateTime.Now.ToString("HH:mm") + " от " + state.clientEP.Address + " получена строка: " + message);

            byte[] answer = Encoding.UTF8.GetBytes("Привет, клиент!");
            ns.BeginSend(answer, 0, answer.Length, SocketFlags.None,
                new AsyncCallback(MySendCallback), state);
        }

        static void MySendCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket ns = state.workSocket;

            ns.EndSend(ia);
            ns.Shutdown(SocketShutdown.Both);
            ns.Close();

            Console.WriteLine("Отправлено: Привет, клиент!");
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
