using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Module3.Task1.Server
{
    // Настройки сервера. Задания 2-4 включают нужные ограничения.
    public class QuoteServerOptions
    {
        public int Port = 21000;
        public int MaxClients = 0;          // 0 - без ограничения
        public int MaxQuotesPerClient = 0;  // 0 - без ограничения
        public bool RequireAuth = false;
        public string UserName = "";
        public string Password = "";
    }

    // Данные одного подключённого клиента.
    public class ClientSession
    {
        public int Id;
        public TcpClient Client;
        public IPEndPoint RemoteEndPoint;
        public DateTime ConnectedAt;
        public string UserName = "";
        public List<string> ReceivedQuotes = new List<string>();
        public bool Authenticated;
    }

    // Сетевой блок сервера. Не зависит от UI: общается только через события.
    public class QuoteServer
    {
        static readonly Encoding NetEncoding = new UnicodeEncoding(false, false);

        readonly object sync = new object();
        readonly List<ClientSession> clients = new List<ClientSession>();
        readonly Random random = new Random();

        TcpListener listener;
        Thread acceptThread;
        bool running;
        int lastId;
        QuoteServerOptions options;

        public event Action<ClientSession> ClientConnected;
        public event Action<ClientSession> ClientDisconnected;
        public event Action<ClientSession, string> QuoteSent;
        public event Action<string> Log;
        public event Action<string> Rejected;

        public bool IsRunning
        {
            get
            {
                lock (sync)
                {
                    return running;
                }
            }
        }

        public int ClientCount
        {
            get
            {
                lock (sync)
                {
                    return clients.Count;
                }
            }
        }

        public void Start(QuoteServerOptions serverOptions)
        {
            options = serverOptions;

            listener = new TcpListener(IPAddress.Any, options.Port);
            listener.Start();

            lock (sync)
            {
                running = true;
            }

            acceptThread = new Thread(AcceptLoop);
            acceptThread.IsBackground = true;
            acceptThread.Start();

            OnLog("Сервер запущен на порту " + options.Port + " в " + DateTime.Now.ToString("HH:mm:ss"));
            OnLog("Набор цитат сервера: " + string.Join(" | ", Quotes.All));
        }

        public void Stop()
        {
            lock (sync)
            {
                running = false;
            }

            try
            {
                if (listener != null)
                {
                    listener.Stop();
                }
            }
            catch (Exception)
            {
            }

            List<ClientSession> copy;
            lock (sync)
            {
                copy = new List<ClientSession>(clients);
                clients.Clear();
            }

            foreach (ClientSession session in copy)
            {
                try
                {
                    session.Client.Close();
                }
                catch (Exception)
                {
                }
            }

            OnLog("Сервер остановлен в " + DateTime.Now.ToString("HH:mm:ss"));
        }

        void AcceptLoop()
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    break; // listener.Stop()
                }

                IPEndPoint ep = (IPEndPoint)client.Client.RemoteEndPoint;

                ClientSession session = new ClientSession();
                session.Client = client;
                session.RemoteEndPoint = ep;
                session.ConnectedAt = DateTime.Now;

                bool overloaded;
                lock (sync)
                {
                    overloaded = options.MaxClients > 0 && clients.Count >= options.MaxClients;
                }

                if (overloaded)
                {
                    RejectClient(client, ep);
                    continue;
                }

                lock (sync)
                {
                    lastId++;
                    session.Id = lastId;
                    clients.Add(session);
                }

                OnLog("Клиент #" + session.Id + " подключился: " + ep.Address + ":" + ep.Port
                      + " в " + session.ConnectedAt.ToString("HH:mm:ss"));
                OnClientConnected(session);

                Thread thread = new Thread(delegate() { HandleClient(session); });
                thread.IsBackground = true;
                thread.Start();
            }
        }

        void RejectClient(TcpClient client, IPEndPoint ep)
        {
            try
            {
                using (NetworkStream stream = client.GetStream())
                {
                    stream.ReadTimeout = 1000;

                    using (StreamReader reader = new StreamReader(stream, NetEncoding))
                    using (StreamWriter writer = new StreamWriter(stream, NetEncoding))
                    {
                        writer.AutoFlush = true;

                        // Дочитываем приветствие клиента, иначе при закрытии
                        // сокет отправит RST и сообщение BUSY может потеряться.
                        try
                        {
                            reader.ReadLine();
                        }
                        catch (Exception)
                        {
                        }

                        writer.WriteLine("BUSY Сервер под максимальной нагрузкой. Попробуйте подключиться позже.");
                    }
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                try
                {
                    client.Close();
                }
                catch (Exception)
                {
                }
            }

            string text = "Отклонено подключение " + ep.Address + ":" + ep.Port + " в "
                          + DateTime.Now.ToString("HH:mm:ss") + ": превышен лимит клиентов ("
                          + options.MaxClients + ")";
            OnLog(text);
            OnRejected(text);
        }

        void HandleClient(ClientSession session)
        {
            TcpClient client = session.Client;
            string reason = "соединение закрыто";

            try
            {
                NetworkStream stream = client.GetStream();

                using (StreamReader reader = new StreamReader(stream, NetEncoding))
                using (StreamWriter writer = new StreamWriter(stream, NetEncoding))
                {
                    writer.AutoFlush = true;

                    string hello = reader.ReadLine();
                    if (hello == null)
                    {
                        reason = "не получено приветствие";
                        return;
                    }

                    string[] parts = hello.Split(new char[] { ' ' }, 3);
                    if (parts.Length >= 2)
                    {
                        session.UserName = parts[1];
                    }
                    string password = parts.Length >= 3 ? parts[2] : "";

                    if (options.RequireAuth)
                    {
                        if (session.UserName != options.UserName || password != options.Password)
                        {
                            writer.WriteLine("ERROR Неверное имя пользователя или пароль.");
                            OnLog("Клиент #" + session.Id + " (" + session.RemoteEndPoint.Address
                                  + ") не прошёл проверку имени и пароля");
                            reason = "отказ в авторизации";
                            return;
                        }
                    }

                    if (session.UserName.Length == 0)
                    {
                        session.UserName = "гость";
                    }

                    session.Authenticated = true;
                    writer.WriteLine("WELCOME Добро пожаловать, " + session.UserName + "!");

                    while (true)
                    {
                        string line = reader.ReadLine();
                        if (line == null)
                        {
                            reason = "сервер закрыл соединение";
                            break;
                        }

                        line = line.Trim();
                        if (line.Length == 0)
                        {
                            continue;
                        }

                        string[] cmd = line.Split(new char[] { ' ' }, 2);
                        string name = cmd[0].ToUpperInvariant();

                        if (name == "QUOTE")
                        {
                            if (options.MaxQuotesPerClient > 0
                                && session.ReceivedQuotes.Count >= options.MaxQuotesPerClient)
                            {
                                writer.WriteLine("LIMIT Достигнут максимум цитат (" + options.MaxQuotesPerClient
                                                 + "). Соединение будет закрыто.");
                                OnLog("Клиент #" + session.Id + " (" + session.UserName
                                      + ") достиг лимита цитат: " + options.MaxQuotesPerClient);
                                reason = "достигнут лимит цитат";
                                break;
                            }

                            string quote = Quotes.Next(random);
                            session.ReceivedQuotes.Add(quote);
                            writer.WriteLine("QUOTE " + quote);

                            OnLog("Клиент #" + session.Id + " (" + session.UserName
                                  + ") получил цитату: " + quote);
                            OnQuoteSent(session, quote);
                        }
                        else if (name == "BYE")
                        {
                            writer.WriteLine("BYE До свидания!");
                            reason = "клиент отсоединился";
                            break;
                        }
                        else
                        {
                            writer.WriteLine("ERROR Неизвестная команда: " + name);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reason = "ошибка: " + ex.Message;
            }
            finally
            {
                try
                {
                    client.Close();
                }
                catch (Exception)
                {
                }

                lock (sync)
                {
                    clients.Remove(session);
                }

                string quotes = session.ReceivedQuotes.Count == 0
                    ? "нет"
                    : string.Join(" | ", session.ReceivedQuotes.ToArray());

                OnLog("Клиент #" + session.Id + " (" + session.UserName + ") отключился в "
                      + DateTime.Now.ToString("HH:mm:ss") + ". Причина: " + reason
                      + ". Набор цитат: " + quotes);

                OnClientDisconnected(session);
            }
        }

        void OnLog(string text)
        {
            if (Log != null)
            {
                Log(text);
            }
        }

        void OnClientConnected(ClientSession session)
        {
            if (ClientConnected != null)
            {
                ClientConnected(session);
            }
        }

        void OnClientDisconnected(ClientSession session)
        {
            if (ClientDisconnected != null)
            {
                ClientDisconnected(session);
            }
        }

        void OnQuoteSent(ClientSession session, string quote)
        {
            if (QuoteSent != null)
            {
                QuoteSent(session, quote);
            }
        }

        void OnRejected(string text)
        {
            if (Rejected != null)
            {
                Rejected(text);
            }
        }
    }
}
