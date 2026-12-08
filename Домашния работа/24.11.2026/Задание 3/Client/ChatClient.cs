using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Homework.Task3.Client
{
    // Сетевой блок клиента. Не зависит от формы: общается только через события.
    public class ChatClient
    {
        private Socket socket;
        private StringBuilder pending = new StringBuilder();
        private readonly object sync = new object();

        public event Action<string> Connected;
        public event Action<string> MessageReceived;
        public event Action Disconnected;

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
                    return socket != null;
                }
            }
        }

        public void Connect(string host, int port)
        {
            Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            lock (sync)
            {
                socket = s;
                pending.Clear();
            }

            IPEndPoint ep = new IPEndPoint(IPAddress.Parse(host), port);
            s.BeginConnect(ep, new AsyncCallback(MyConnectCallback), s);
        }

        public void Send(string text)
        {
            Socket s;
            lock (sync)
            {
                s = socket;
            }

            if (s == null)
            {
                return;
            }

            try
            {
                s.Send(Encoding.UTF8.GetBytes(text + "\n"));
            }
            catch (Exception)
            {
                Closed(s);
            }
        }

        public void Close()
        {
            Socket s;
            lock (sync)
            {
                s = socket;
                socket = null;
            }

            if (s == null)
            {
                return;
            }

            try
            {
                s.Shutdown(SocketShutdown.Both);
            }
            catch (Exception)
            {
            }

            try
            {
                s.Close();
            }
            catch (Exception)
            {
            }

            if (Disconnected != null)
            {
                Disconnected();
            }
        }

        private void MyConnectCallback(IAsyncResult ia)
        {
            Socket s = (Socket)ia.AsyncState;

            try
            {
                s.EndConnect(ia);
            }
            catch (Exception)
            {
                Closed(s);
                return;
            }

            IPEndPoint ep = (IPEndPoint)s.RemoteEndPoint;
            if (Connected != null)
            {
                Connected(ep.Address.ToString());
            }

            StateObject state = new StateObject();
            state.workSocket = s;

            try
            {
                s.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                    new AsyncCallback(MyReceiveCallback), state);
            }
            catch (Exception)
            {
                Closed(s);
            }
        }

        private void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket s = state.workSocket;

            int l;
            try
            {
                l = s.EndReceive(ia);
            }
            catch (Exception)
            {
                Closed(s);
                return;
            }

            if (l <= 0)
            {
                Closed(s);
                return;
            }

            List<string> lines = new List<string>();

            lock (sync)
            {
                if (s != socket)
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
                current = (s == socket);
            }

            if (!current)
            {
                return;
            }

            try
            {
                s.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                    new AsyncCallback(MyReceiveCallback), state);
            }
            catch (Exception)
            {
                Closed(s);
            }
        }

        private void Closed(Socket s)
        {
            bool current = false;

            lock (sync)
            {
                if (s == socket)
                {
                    socket = null;
                    current = true;
                }
            }

            try
            {
                s.Close();
            }
            catch (Exception)
            {
            }

            if (current && Disconnected != null)
            {
                Disconnected();
            }
        }
    }
}
