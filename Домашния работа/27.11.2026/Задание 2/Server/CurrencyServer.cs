using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Currency.Task2.Server
{
    // Настройки сервера. Задания 2-4 включают нужные ограничения.
    public class CurrencyServerOptions
    {
        public int Port = 21100;
        public int MaxClients = 0;            // 0 - без ограничения
        public int MaxRequestsPerClient = 0;  // 0 - без ограничения
        public int CooldownSeconds = 60;      // пауза после превышения лимита
        public bool RequireAuth = false;
        public Dictionary<string, string> Users = new Dictionary<string, string>();
    }

    // Данные одного подключённого клиента.
    public class ClientSession
    {
        public int Id;
        public TcpClient Client;
        public IPEndPoint RemoteEndPoint;
        public DateTime ConnectedAt;
        public string UserName = "";
        public bool Authenticated;
        public List<string> History = new List<string>();

        public string Address
        {
            get { return RemoteEndPoint.Address + ":" + RemoteEndPoint.Port; }
        }
    }

    // Сетевой блок сервера. Не зависит от UI: общается только через события.
    public class CurrencyServer
    {
        static readonly Encoding NetEncoding = new UnicodeEncoding(false, false);

        readonly object sync = new object();
        readonly List<ClientSession> clients = new List<ClientSession>();
        readonly Dictionary<string, DateTime> blocked = new Dictionary<string, DateTime>();

        TcpListener listener;
        Thread acceptThread;
        bool running;
        int lastId;
        CurrencyServerOptions options;

        public event Action<ClientSession> ClientConnected;
        public event Action<ClientSession> ClientDisconnected;
        public event Action<ClientSession, string> RateSent;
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

        public void Start(CurrencyServerOptions serverOptions)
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
            OnLog("Курсы валют (к рублю): " + Rates.Table());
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
                string ip = ep.Address.ToString();

                int wait;
                if (IsBlocked(ip, out wait))
                {
                    RejectClient(client, ep,
                        "BUSY Слишком много запросов. Попробуйте подключиться через " + wait + " сек.",
                        "Отклонено подключение " + ip + ":" + ep.Port + " в "
                        + DateTime.Now.ToString("HH:mm:ss")
                        + ": действует пауза после превышения лимита запросов");
                    continue;
                }

                bool overloaded;
                lock (sync)
                {
                    overloaded = options.MaxClients > 0 && clients.Count >= options.MaxClients;
                }

                if (overloaded)
                {
                    RejectClient(client, ep,
                        "BUSY Сервер под максимальной нагрузкой. Попробуйте подключиться позже.",
                        "Отклонено подключение " + ip + ":" + ep.Port + " в "
                        + DateTime.Now.ToString("HH:mm:ss") + ": превышен лимит клиентов ("
                        + options.MaxClients + ")");
                    continue;
                }

                ClientSession session = new ClientSession();
                session.Client = client;
                session.RemoteEndPoint = ep;
                session.ConnectedAt = DateTime.Now;

                lock (sync)
                {
                    lastId++;
                    session.Id = lastId;
                    clients.Add(session);
                }

                OnLog("Клиент #" + session.Id + " подключился: " + session.Address
                      + " в " + session.ConnectedAt.ToString("HH:mm:ss"));
                OnClientConnected(session);

                Thread thread = new Thread(delegate() { HandleClient(session); });
                thread.IsBackground = true;
                thread.Start();
            }
        }

        void RejectClient(TcpClient client, IPEndPoint ep, string message, string logText)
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
                        // сокет отправит RST и сообщение может потеряться.
                        try
                        {
                            reader.ReadLine();
                        }
                        catch (Exception)
                        {
                        }

                        writer.WriteLine(message);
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

            OnLog(logText);
            OnRejected(logText);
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
                        session.UserName = parts[1].Trim();
                    }
                    string password = parts.Length >= 3 ? parts[2] : "";

                    if (options.RequireAuth)
                    {
                        if (session.UserName.Length == 0
                            || !options.Users.ContainsKey(session.UserName)
                            || options.Users[session.UserName] != password)
                        {
                            writer.WriteLine("ERROR Неверное имя пользователя или пароль.");
                            OnLog("Клиент #" + session.Id + " (" + session.Address
                                  + ") не прошёл проверку имени и пароля: " + session.UserName);
                            reason = "отказ в авторизации";
                            return;
                        }
                    }

                    if (session.UserName.Length == 0)
                    {
                        session.UserName = "гость";
                    }

                    session.Authenticated = true;
                    writer.WriteLine("WELCOME Добро пожаловать, " + session.UserName
                                     + "! Пришлите две валюты, например: USD EUR");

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

                        if (line.ToUpperInvariant() == "BYE")
                        {
                            writer.WriteLine("BYE До свидания!");
                            reason = "клиент отсоединился";
                            break;
                        }

                        string[] pair = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                        if (pair.Length != 2)
                        {
                            writer.WriteLine("ERROR Пришлите два кода валют, например: USD EUR");
                            continue;
                        }

                        string from = Rates.Normalize(pair[0]);
                        string to = Rates.Normalize(pair[1]);

                        if (!Rates.Exists(from) || !Rates.Exists(to))
                        {
                            string bad = Rates.Exists(from) ? pair[1] : pair[0];
                            writer.WriteLine("ERROR Неизвестная валюта: " + bad);
                            OnLog("Клиент #" + session.Id + " (" + session.UserName
                                  + ") запросил неизвестную валюту: " + bad);
                            continue;
                        }

                        string answer = Rates.Format(from, to);
                        writer.WriteLine("RATE " + answer);
                        session.History.Add(answer);

                        OnLog("Клиент #" + session.Id + " (" + session.UserName
                              + ") получил курс: " + answer);
                        OnRateSent(session, answer);

                        if (options.MaxRequestsPerClient > 0
                            && session.History.Count >= options.MaxRequestsPerClient)
                        {
                            writer.WriteLine("LIMIT Достигнут максимум запросов ("
                                             + options.MaxRequestsPerClient
                                             + "). Соединение закрыто. Следующая сессия возможна через "
                                             + options.CooldownSeconds + " секунд.");

                            Block(session.RemoteEndPoint.Address.ToString());
                            OnLog("Клиент #" + session.Id + " (" + session.UserName
                                  + ") достиг лимита запросов: " + options.MaxRequestsPerClient);
                            reason = "достигнут лимит запросов";
                            break;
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

                string history = session.History.Count == 0
                    ? "нет"
                    : string.Join(" | ", session.History.ToArray());

                OnLog("Клиент #" + session.Id + " (" + session.UserName + ") отключился в "
                      + DateTime.Now.ToString("HH:mm:ss") + ". Причина: " + reason
                      + ". Полученные курсы: " + history);

                OnClientDisconnected(session);
            }
        }

        void Block(string ip)
        {
            lock (sync)
            {
                blocked[ip] = DateTime.Now.AddSeconds(options.CooldownSeconds);
            }
        }

        bool IsBlocked(string ip, out int seconds)
        {
            seconds = 0;

            lock (sync)
            {
                DateTime until;
                if (!blocked.TryGetValue(ip, out until))
                {
                    return false;
                }

                double left = (until - DateTime.Now).TotalSeconds;
                if (left <= 0)
                {
                    blocked.Remove(ip);
                    return false;
                }

                seconds = (int)Math.Ceiling(left);
                return true;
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

        void OnRateSent(ClientSession session, string answer)
        {
            if (RateSent != null)
            {
                RateSent(session, answer);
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
