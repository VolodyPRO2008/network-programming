using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Homework.Task3.Server
{
    // Сетевой блок сервера. Не зависит от формы: общается только через события.
    public class ChatServer
    {
        private Socket listenSocket;
        private Socket client;
        private StringBuilder pending = new StringBuilder();
        private readonly object sync = new object();

        public event Action<string> ClientConnected;
        public event Action<string> MessageReceived;
        public event Action ClientDisconnected;

        private class StateObject
        {
            public Socket workSocket;
            public byte[] buffer = new byte[4096];
        }

        public bool IsConnected
        {
            get
            {
                lock (sync)
                {
                    return client != null;
                }
            }
        }

        public void Start(int port)
        {
            listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listenSocket.Bind(new IPEndPoint(IPAddress.Any, port));
            listenSocket.Listen(1);
            listenSocket.BeginAccept(new AsyncCallback(MyAcceptCallback), null);
        }

        public void Stop()
        {
            if (listenSocket != null)
            {
                try
                {
                    listenSocket.Close();
                }
                catch (Exception)
                {
                }

                listenSocket = null;
            }

            CloseClient();
        }

        public void Send(string text)
        {
            Socket ns;
            lock (sync)
            {
                ns = client;
            }

            if (ns == null)
            {
                return;
            }

            try
            {
                ns.Send(Encoding.UTF8.GetBytes(text + "\n"));
            }
            catch (Exception)
            {
                Closed(ns);
            }
        }

        public void CloseClient()
        {
            Socket ns;
            lock (sync)
            {
                ns = client;
                client = null;
            }

            if (ns == null)
            {
                return;
            }

            try
            {
                ns.Shutdown(SocketShutdown.Both);
            }
            catch (Exception)
            {
            }

            try
            {
                ns.Close();
            }
            catch (Exception)
            {
            }

            if (ClientDisconnected != null)
            {
                ClientDisconnected();
            }
        }

        private void MyAcceptCallback(IAsyncResult ia)
        {
            Socket ns;
            try
            {
                ns = listenSocket.EndAccept(ia);
            }
            catch (Exception)
            {
                return;
            }

            lock (sync)
            {
                pending.Clear();
                Socket old = client;
                client = ns;

                if (old != null)
                {
                    try
                    {
                        old.Close();
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            IPEndPoint ep = (IPEndPoint)ns.RemoteEndPoint;
            if (ClientConnected != null)
            {
                ClientConnected(ep.Address.ToString());
            }

            try
            {
                listenSocket.BeginAccept(new AsyncCallback(MyAcceptCallback), null);
            }
            catch (Exception)
            {
            }

            StateObject state = new StateObject();
            state.workSocket = ns;

            try
            {
                ns.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                    new AsyncCallback(MyReceiveCallback), state);
            }
            catch (Exception)
            {
                Closed(ns);
            }
        }

        private void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket ns = state.workSocket;

            int l;
            try
            {
                l = ns.EndReceive(ia);
            }
            catch (Exception)
            {
                Closed(ns);
                return;
            }

            if (l <= 0)
            {
                Closed(ns);
                return;
            }

            List<string> lines = new List<string>();

            lock (sync)
            {
                if (ns != client)
                {
                    return;
                }

                pending.Append(Encoding.UTF8.GetString(state.buffer, 0, l));

                while (true)
                {
                    string all = pending.ToString();
                    int index = all.IndexOf('\n');
                    if (index < 0)
                    {
                        break;
                    }

                    lines.Add(all.Substring(0, index).TrimEnd('\r'));
                    pending.Remove(0, index + 1);
                }
            }

            foreach (string line in lines)
            {
                if (MessageReceived != null)
                {
                    MessageReceived(line);
                }
            }

            bool current;
            lock (sync)
            {
                current = (ns == client);
            }

            if (!current)
            {
                return;
            }

            try
            {
                ns.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                    new AsyncCallback(MyReceiveCallback), state);
            }
            catch (Exception)
            {
                Closed(ns);
            }
        }

        private void Closed(Socket ns)
        {
            bool current = false;

            lock (sync)
            {
                if (ns == client)
                {
                    client = null;
                    current = true;
                }
            }

            try
            {
                ns.Close();
            }
            catch (Exception)
            {
            }

            if (current && ClientDisconnected != null)
            {
                ClientDisconnected();
            }
        }
    }
}
