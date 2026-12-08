using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Currency.Task4.Client
{
    // Сетевой блок клиента. Не зависит от UI: общается только через события.
    public class CurrencyClient
    {
        static readonly Encoding NetEncoding = new UnicodeEncoding(false, false);

        readonly object sync = new object();
        TcpClient client;
        StreamReader reader;
        StreamWriter writer;
        Thread receiveThread;
        bool closing;

        public event Action Connected;
        public event Action<string> RateReceived;
        public event Action<string> ServerMessage;
        public event Action<string> Disconnected;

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

        public void Connect(string host, int port, string userName, string password)
        {
            TcpClient tcp = new TcpClient();
            tcp.Connect(host, port);

            NetworkStream stream = tcp.GetStream();
            reader = new StreamReader(stream, NetEncoding);
            writer = new StreamWriter(stream, NetEncoding);
            writer.AutoFlush = true;

            lock (sync)
            {
                client = tcp;
                closing = false;
            }

            writer.WriteLine("HELLO " + userName + " " + password);

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }

        public void RequestRate(string from, string to)
        {
            Send(from + " " + to);
        }

        public void Disconnect()
        {
            Send("BYE");
        }

        void Send(string line)
        {
            StreamWriter current;
            lock (sync)
            {
                current = writer;
            }

            if (current == null)
            {
                return;
            }

            try
            {
                current.WriteLine(line);
            }
            catch (Exception ex)
            {
                Close("ошибка отправки: " + ex.Message);
            }
        }

        void ReceiveLoop()
        {
            string reason = "сервер закрыл соединение";

            try
            {
                while (true)
                {
                    string line = reader.ReadLine();
                    if (line == null)
                    {
                        break;
                    }

                    line = line.Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    string[] parts = line.Split(new char[] { ' ' }, 2);
                    string name = parts[0].ToUpperInvariant();
                    string text = parts.Length > 1 ? parts[1] : "";

                    if (name == "WELCOME")
                    {
                        OnConnected();
                        OnServerMessage(text);
                    }
                    else if (name == "RATE")
                    {
                        OnRateReceived(text);
                    }
                    else if (name == "BYE")
                    {
                        OnServerMessage(text);
                        reason = "клиент отсоединился";
                        break;
                    }
                    else if (name == "LIMIT")
                    {
                        OnServerMessage(text);
                        reason = "достигнут лимит запросов";
                    }
                    else if (name == "BUSY")
                    {
                        OnServerMessage(text);
                        reason = "сервер занят";
                    }
                    else if (name == "ERROR")
                    {
                        OnServerMessage(text);
                        reason = "ошибка: " + text;
                    }
                    else
                    {
                        OnServerMessage(line);
                    }
                }
            }
            catch (Exception ex)
            {
                reason = "ошибка: " + ex.Message;
            }
            finally
            {
                Close(reason);
            }
        }

        void Close(string reason)
        {
            TcpClient current;
            bool notify = false;

            lock (sync)
            {
                current = client;
                client = null;
                reader = null;
                writer = null;

                if (!closing)
                {
                    closing = true;
                    notify = true;
                }
            }

            if (current != null)
            {
                try
                {
                    current.Close();
                }
                catch (Exception)
                {
                }
            }

            if (notify)
            {
                OnDisconnected(reason);
            }
        }

        void OnConnected()
        {
            if (Connected != null)
            {
                Connected();
            }
        }

        void OnRateReceived(string text)
        {
            if (RateReceived != null)
            {
                RateReceived(text);
            }
        }

        void OnServerMessage(string text)
        {
            if (ServerMessage != null)
            {
                ServerMessage(text);
            }
        }

        void OnDisconnected(string reason)
        {
            if (Disconnected != null)
            {
                Disconnected(reason);
            }
        }
    }
}
