using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Practical.Price
{
    // Сведения о клиенте для окон и журнала.
    public class ClientInfo
    {
        public string Id;
        public string EndPoint;
        public DateTime ConnectedAt;
        public DateTime LastActivity;
        public int TotalRequests;
        public int PriceRequests;
        public DateTime WindowStart;
        public int WindowRequests;

        public double IdleSeconds
        {
            get { return Math.Max(0, (DateTime.UtcNow - LastActivity).TotalSeconds); }
        }
    }

    // UDP-сервер цен. В отличие от TCP, отдельного соединения нет:
    // клиент регистрируется сообщением REG, сервер запоминает его адрес
    // и считает клиента «подключённым» до BYE или до отключения по неактивности.
    // Один цикл приёма обслуживает сразу много клиентов.
    public class PriceServer : IDisposable
    {
        public event Action<string> Message;
        public event Action<ClientInfo> ClientConnected;
        public event Action<ClientInfo> ClientDisconnected;
        public event Action ClientsChanged;
        public event Action<ClientInfo, string, string> PriceServed;

        class Session
        {
            public string Id;
            public IPEndPoint EndPoint;
            public DateTime ConnectedAt;
            public DateTime LastActivity;
            public int TotalRequests;
            public int PriceRequests;
            public DateTime WindowStart;
            public int WindowRequests;
        }

        readonly object sync = new object();
        readonly Dictionary<string, Session> sessions =
            new Dictionary<string, Session>(StringComparer.OrdinalIgnoreCase);
        readonly ServerSettings settings;

        UdpClient udp;
        Thread receiver;
        Thread cleaner;
        volatile bool running;

        public PriceServer(ServerSettings settings)
        {
            this.settings = settings;
        }

        public bool IsRunning
        {
            get { return running; }
        }

        public int ClientCount
        {
            get
            {
                lock (sync)
                {
                    return sessions.Count;
                }
            }
        }

        public void Start()
        {
            if (running)
            {
                return;
            }

            UdpClient socket = new UdpClient();
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, settings.Port));

            udp = socket;
            running = true;

            lock (sync)
            {
                sessions.Clear();
            }

            receiver = new Thread(ReceiveLoop);
            receiver.IsBackground = true;
            receiver.Name = "UDP-приём";
            receiver.Start();

            if (settings.InactivitySeconds > 0)
            {
                cleaner = new Thread(CleanerLoop);
                cleaner.IsBackground = true;
                cleaner.Name = "Контроль неактивности";
                cleaner.Start();
            }

            Raise(Message, "Сервер запущен на порту " + settings.Port + ". " + settings.LimitsText());
        }

        public void Stop()
        {
            if (!running)
            {
                return;
            }

            running = false;

            try
            {
                if (udp != null)
                {
                    udp.Close();
                }
            }
            catch (Exception)
            {
                // Сокет уже закрыт.
            }

            Join(receiver);
            Join(cleaner);

            int count;

            lock (sync)
            {
                count = sessions.Count;
                sessions.Clear();
            }

            Raise(ClientsChanged);
            Raise(Message, "Сервер остановлен. Отключено клиентов: " + count + ".");
        }

        public void Kick(string id)
        {
            Session session = null;
            ClientInfo info = null;

            lock (sync)
            {
                if (sessions.TryGetValue(id, out session))
                {
                    sessions.Remove(id);
                    info = ToInfo(session);
                }
            }

            if (session == null)
            {
                return;
            }

            SendTo(session.EndPoint, Msg.Join(Msg.Kick, "kick"));
            Raise(ClientDisconnected, info);
            Raise(ClientsChanged);
            Raise(Message, "Клиент " + session.Id + " отключён администратором.");
        }

        public List<ClientInfo> GetClients()
        {
            List<ClientInfo> list = new List<ClientInfo>();

            lock (sync)
            {
                foreach (Session session in sessions.Values)
                {
                    list.Add(ToInfo(session));
                }
            }

            list.Sort(delegate(ClientInfo a, ClientInfo b)
            {
                return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        void ReceiveLoop()
        {
            while (running)
            {
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] data;

                try
                {
                    data = udp.Receive(ref remote);
                }
                catch (SocketException)
                {
                    if (!running)
                    {
                        return;
                    }

                    continue;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (!running)
                    {
                        return;
                    }

                    Raise(Message, "Ошибка приёма: " + ex.Message);
                    continue;
                }

                string text = Encoding.UTF8.GetString(data).Trim();

                if (text.Length == 0)
                {
                    continue;
                }

                try
                {
                    Handle(text, remote);
                }
                catch (Exception ex)
                {
                    Raise(Message, "Ошибка обработки запроса: " + ex.Message);
                }
            }
        }

        void Handle(string text, IPEndPoint remote)
        {
            string[] fields = Msg.Split(text);
            string type = Msg.Field(fields, 0).ToUpperInvariant();
            string id = Msg.Field(fields, 1);
            string seq = Msg.Field(fields, 2);

            if (type == Msg.Register)
            {
                Register(id, seq, remote);
                return;
            }

            Session session;

            lock (sync)
            {
                if (!sessions.TryGetValue(id, out session))
                {
                    session = null;
                }
                else
                {
                    // Любое сообщение считается признаком активности.
                    session.LastActivity = DateTime.UtcNow;
                    session.EndPoint = remote;
                    session.TotalRequests++;
                }
            }

            if (session == null)
            {
                SendTo(remote, Msg.Join(Msg.Error, seq, Msg.ErrNotRegistered, "Сначала подключитесь (REG)."));
                Raise(Message, "Запрос от неизвестного клиента " + id + " (" + remote + "): отклонён.");
                return;
            }

            if (type == Msg.Price)
            {
                Price(session, seq, Msg.Field(fields, 3));
                return;
            }

            if (type == Msg.List)
            {
                ListParts(session, seq);
                return;
            }

            if (type == Msg.Ping)
            {
                SendTo(session.EndPoint, Msg.Join(Msg.Pong, seq));
                Raise(Message, "Клиент " + session.Id + ": проверка связи (PING).");
                return;
            }

            if (type == Msg.Bye)
            {
                Bye(session, seq);
                return;
            }

            SendTo(session.EndPoint, Msg.Join(Msg.Error, seq, Msg.ErrUnknownCommand, type));
        }

        void Register(string id, string seq, IPEndPoint remote)
        {
            if (string.IsNullOrEmpty(id))
            {
                SendTo(remote, Msg.Join(Msg.Error, seq, Msg.ErrBadRequest, "Пустой идентификатор."));
                return;
            }

            Session session = null;
            ClientInfo info = null;
            bool added = false;
            bool full = false;

            lock (sync)
            {
                if (sessions.TryGetValue(id, out session))
                {
                    session.LastActivity = DateTime.UtcNow;
                    session.EndPoint = remote;
                    session.TotalRequests++;
                }
                else if (settings.MaxClients > 0 && sessions.Count >= settings.MaxClients)
                {
                    full = true;
                }
                else
                {
                    session = new Session();
                    session.Id = id;
                    session.EndPoint = remote;
                    session.ConnectedAt = DateTime.UtcNow;
                    session.LastActivity = session.ConnectedAt;
                    session.WindowStart = session.ConnectedAt;
                    sessions.Add(id, session);
                    added = true;
                }

                if (session != null)
                {
                    info = ToInfo(session);
                }
            }

            if (full)
            {
                SendTo(remote, Msg.Join(Msg.Error, seq, Msg.ErrFull,
                    "Сервер заполнен, клиентов не больше " + settings.MaxClients + "."));
                Raise(Message, "Отказ клиенту " + id + ": сервер заполнен (" + settings.MaxClients + ").");
                return;
            }

            SendTo(remote, Msg.Join(Msg.Ok, seq, id));

            if (added)
            {
                Raise(ClientConnected, info);
                Raise(ClientsChanged);
                Raise(Message, "Клиент " + id + " подключился (" + remote + ").");
            }
            else
            {
                Raise(ClientsChanged);
                Raise(Message, "Клиент " + id + " подтвердил подключение (" + remote + ").");
            }
        }

        void Price(Session session, string seq, string partName)
        {
            IPEndPoint target;
            string clientId;
            ClientInfo info;
            PartInfo part = null;
            string error = null;
            string detail = string.Empty;
            string priceText = null;

            lock (sync)
            {
                DateTime now = DateTime.UtcNow;
                session.PriceRequests++;
                target = session.EndPoint;
                clientId = session.Id;

                if (settings.RateLimit > 0)
                {
                    if (session.WindowStart == default(DateTime) ||
                        now >= session.WindowStart.AddSeconds(settings.RateWindowSeconds))
                    {
                        session.WindowStart = now;
                        session.WindowRequests = 0;
                    }

                    if (session.WindowRequests >= settings.RateLimit)
                    {
                        int wait = (int)Math.Ceiling(
                            (session.WindowStart.AddSeconds(settings.RateWindowSeconds) - now).TotalSeconds);

                        error = Msg.ErrLimit;
                        detail = Math.Max(1, wait).ToString(CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        session.WindowRequests++;
                        part = settings.FindPart(partName);
                    }
                }
                else
                {
                    part = settings.FindPart(partName);
                }

                if (error == null && part == null)
                {
                    error = Msg.ErrNoPart;
                    detail = partName;
                }

                if (error == null)
                {
                    priceText = Money.Raw(part.Price);
                }

                info = ToInfo(session);
            }

            if (error == null)
            {
                SendTo(target, Msg.Join(Msg.Price, seq, part.Name, priceText));
                Raise(PriceServed, info, part.Name, priceText);
                Raise(Message, "Клиент " + clientId + ": цена «" + part.Name + "» = " + Money.Format(part.Price) + ".");
            }
            else
            {
                SendTo(target, Msg.Join(Msg.Error, seq, error, detail));
                Raise(PriceServed, info, partName, "ОТКАЗ: " + error + " " + detail);

                if (error == Msg.ErrLimit)
                {
                    Raise(Message, "Клиент " + clientId + ": превышен лимит запросов, отказ на " + detail + " с.");
                }
                else
                {
                    Raise(Message, "Клиент " + clientId + ": деталь «" + partName + "» не найдена.");
                }
            }
        }

        void ListParts(Session session, string seq)
        {
            IPEndPoint target;
            string clientId;

            lock (sync)
            {
                target = session.EndPoint;
                clientId = session.Id;
            }

            StringBuilder builder = new StringBuilder();

            foreach (PartInfo part in settings.Parts)
            {
                if (builder.Length > 0)
                {
                    builder.Append(';');
                }

                builder.Append(part.Name);
                builder.Append('=');
                builder.Append(Money.Raw(part.Price));
            }

            SendTo(target, Msg.Join(Msg.List, seq, builder.ToString()));
            Raise(Message, "Клиент " + clientId + ": запросил список деталей (" + settings.Parts.Count + ").");
        }

        void Bye(Session session, string seq)
        {
            IPEndPoint target;
            ClientInfo info;

            lock (sync)
            {
                sessions.Remove(session.Id);
                target = session.EndPoint;
                info = ToInfo(session);
            }

            SendTo(target, Msg.Join(Msg.Bye, seq));
            Raise(ClientDisconnected, info);
            Raise(ClientsChanged);
            Raise(Message, "Клиент " + session.Id + " отключился.");
        }

        void CleanerLoop()
        {
            while (running)
            {
                Thread.Sleep(1000);

                if (!running)
                {
                    return;
                }

                List<Session> expired = new List<Session>();
                DateTime now = DateTime.UtcNow;

                lock (sync)
                {
                    foreach (Session session in sessions.Values)
                    {
                        if ((now - session.LastActivity).TotalSeconds >= settings.InactivitySeconds)
                        {
                            expired.Add(session);
                        }
                    }

                    foreach (Session session in expired)
                    {
                        sessions.Remove(session.Id);
                    }
                }

                foreach (Session session in expired)
                {
                    SendTo(session.EndPoint,
                        Msg.Join(Msg.Kick, "timeout", settings.InactivitySeconds.ToString(CultureInfo.InvariantCulture)));
                    Raise(ClientDisconnected, ToInfo(session));
                    Raise(Message, "Клиент " + session.Id + " отключён по неактивности (" +
                                   settings.InactivitySeconds + " с).");
                }

                if (expired.Count > 0)
                {
                    Raise(ClientsChanged);
                }
            }
        }

        void SendTo(IPEndPoint target, string text)
        {
            try
            {
                UdpClient socket = udp;

                if (socket == null)
                {
                    return;
                }

                byte[] data = Encoding.UTF8.GetBytes(text);
                socket.Send(data, data.Length, target);
            }
            catch (Exception ex)
            {
                if (running)
                {
                    Raise(Message, "Не удалось отправить ответ: " + ex.Message);
                }
            }
        }

        static ClientInfo ToInfo(Session session)
        {
            ClientInfo info = new ClientInfo();
            info.Id = session.Id;
            info.EndPoint = session.EndPoint == null ? string.Empty : session.EndPoint.ToString();
            info.ConnectedAt = session.ConnectedAt;
            info.LastActivity = session.LastActivity;
            info.TotalRequests = session.TotalRequests;
            info.PriceRequests = session.PriceRequests;
            info.WindowStart = session.WindowStart;
            info.WindowRequests = session.WindowRequests;
            return info;
        }

        static void Join(Thread thread)
        {
            if (thread != null)
            {
                try
                {
                    thread.Join(1500);
                }
                catch (Exception)
                {
                    // Поток уже завершился.
                }
            }
        }

        void Raise(string text)
        {
            Action<string> handler = Message;

            if (handler != null)
            {
                try
                {
                    handler(text);
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сервер.
                }
            }
        }

        void Raise(Action handler)
        {
            if (handler != null)
            {
                try
                {
                    handler();
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сервер.
                }
            }
        }

        void Raise<T>(Action<T> handler, T value)
        {
            if (handler != null)
            {
                try
                {
                    handler(value);
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сервер.
                }
            }
        }

        void Raise<T1, T2>(Action<T1, T2> handler, T1 first, T2 second)
        {
            if (handler != null)
            {
                try
                {
                    handler(first, second);
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сервер.
                }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
