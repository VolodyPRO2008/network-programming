using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Practical.Price
{
    // Ответ сервера на один запрос клиента.
    public class Reply
    {
        public bool Ok;
        public bool Kicked;
        public string Error = string.Empty;
        public string Detail = string.Empty;
        public string Value = string.Empty;
        public List<PartInfo> Items = new List<PartInfo>();
        public string Raw = string.Empty;

        public string ErrorText()
        {
            switch (Error)
            {
                case Msg.ErrFull:
                    return "сервер заполнен, попробуйте позже";
                case Msg.ErrLimit:
                    return "превышен лимит запросов, подождите " + Detail + " с";
                case Msg.ErrNotRegistered:
                    return "клиент не подключён";
                case Msg.ErrNoPart:
                    return "деталь не найдена (" + Detail + ")";
                case "TIMEOUT":
                    return "сервер не ответил";
                case "SEND":
                    return "не удалось отправить запрос: " + Detail;
                case "KICK":
                    return "сервер отключил клиента (" + Detail + ")";
                default:
                    return string.IsNullOrEmpty(Detail) ? "ошибка " + Error : Error + ": " + Detail;
            }
        }
    }

    // UDP-клиент: регистрируется на сервере, спрашивает цены и список деталей.
    // Не зависит от интерфейса: консоль и окно используют одни и те же методы.
    public class PriceClient : IDisposable
    {
        public event Action<string> Message;
        public event Action Kicked;

        readonly object sync = new object();
        readonly ClientSettings settings;
        UdpClient udp;
        IPEndPoint server;
        int sequence;
        bool connected;

        public bool IsConnected
        {
            get { return connected; }
        }

        public string ClientId
        {
            get { return settings.ClientId; }
        }

        public PriceClient(ClientSettings settings)
        {
            this.settings = settings;
        }

        public Reply Connect()
        {
            lock (sync)
            {
                CloseSocket();

                try
                {
                    udp = new UdpClient();
                    server = new IPEndPoint(Resolve(settings.Host), settings.Port);
                }
                catch (Exception ex)
                {
                    CloseSocket();
                    return ErrorReply("SEND", ex.Message);
                }

                sequence = 0;
                Reply reply = Request(Msg.Register, null);

                if (reply.Ok)
                {
                    connected = true;
                    Raise(Message, "Подключение к " + server + " выполнено.");
                }
                else
                {
                    CloseSocket();
                }

                return reply;
            }
        }

        public void Disconnect()
        {
            lock (sync)
            {
                if (udp != null && connected)
                {
                    // Прощальное сообщение отправляем без ожидания ответа.
                    try
                    {
                        int seq = ++sequence;
                        byte[] data = Encoding.UTF8.GetBytes(Msg.Join(Msg.Bye, settings.ClientId, seq.ToString(CultureInfo.InvariantCulture)));
                        udp.Send(data, data.Length, server);
                    }
                    catch (Exception)
                    {
                        // Сервер мог уже закрыться — это не ошибка клиента.
                    }
                }

                connected = false;
                CloseSocket();
            }
        }

        public Reply ListParts()
        {
            lock (sync)
            {
                return Request(Msg.List, null);
            }
        }

        public Reply GetPrice(string partName)
        {
            lock (sync)
            {
                return Request(Msg.Price, partName);
            }
        }

        public Reply Ping()
        {
            lock (sync)
            {
                return Request(Msg.Ping, null);
            }
        }

        Reply Request(string type, string extra)
        {
            if (udp == null)
            {
                return ErrorReply("SEND", "клиент не подключён");
            }

            int seq = ++sequence;
            string text = type + "|" + settings.ClientId + "|" + seq.ToString(CultureInfo.InvariantCulture);

            if (extra != null)
            {
                text += "|" + extra;
            }

            try
            {
                byte[] data = Encoding.UTF8.GetBytes(text);
                udp.Send(data, data.Length, server);
            }
            catch (Exception ex)
            {
                return ErrorReply("SEND", ex.Message);
            }

            DateTime deadline = DateTime.UtcNow.AddSeconds(3);

            while (DateTime.UtcNow < deadline)
            {
                int left = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;

                if (left <= 0)
                {
                    break;
                }

                try
                {
                    udp.Client.ReceiveTimeout = left;
                }
                catch (Exception)
                {
                    // Сокет мог закрыться — выход по исключению ниже.
                }

                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] answer;

                try
                {
                    answer = udp.Receive(ref remote);
                }
                catch (SocketException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                string[] fields = Msg.Split(Encoding.UTF8.GetString(answer));
                string kind = Msg.Field(fields, 0).ToUpperInvariant();

                // Внеочередное сообщение сервера об отключении клиента.
                if (kind == Msg.Kick)
                {
                    connected = false;
                    string reason = Msg.Field(fields, 1);
                    Raise(Kicked);
                    Raise(Message, "Сервер отключил клиента: " + reason + ".");

                    Reply kicked = new Reply();
                    kicked.Kicked = true;
                    kicked.Error = "KICK";
                    kicked.Detail = reason;
                    return kicked;
                }

                int answerSeq;

                if (!int.TryParse(Msg.Field(fields, 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out answerSeq) ||
                    answerSeq != seq)
                {
                    // Запоздавший ответ на другой запрос — пропускаем.
                    continue;
                }

                return Parse(fields);
            }

            return ErrorReply("TIMEOUT", "сервер не ответил");
        }

        static Reply Parse(string[] fields)
        {
            Reply reply = new Reply();
            string kind = Msg.Field(fields, 0).ToUpperInvariant();
            reply.Raw = string.Join("|", fields);

            if (kind == Msg.Ok || kind == Msg.Pong || kind == Msg.Bye)
            {
                reply.Ok = true;
                return reply;
            }

            if (kind == Msg.Error)
            {
                reply.Error = Msg.Field(fields, 2);
                reply.Detail = Msg.Field(fields, 3);
                return reply;
            }

            if (kind == Msg.Price)
            {
                reply.Ok = true;
                reply.Detail = Msg.Field(fields, 2);
                reply.Value = Msg.Field(fields, 3);
                return reply;
            }

            if (kind == Msg.List)
            {
                reply.Ok = true;
                string text = Msg.Field(fields, 2);

                foreach (string item in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int equals = item.LastIndexOf('=');

                    if (equals > 0)
                    {
                        reply.Items.Add(new PartInfo(
                            item.Substring(0, equals),
                            Money.Parse(item.Substring(equals + 1))));
                    }
                }

                return reply;
            }

            reply.Error = "UNKNOWN";
            reply.Detail = kind;
            return reply;
        }

        static Reply ErrorReply(string error, string detail)
        {
            Reply reply = new Reply();
            reply.Error = error;
            reply.Detail = detail;
            return reply;
        }

        static IPAddress Resolve(string host)
        {
            IPAddress address;

            if (IPAddress.TryParse(host, out address))
            {
                return address;
            }

            IPAddress[] found = Dns.GetHostAddresses(host);

            foreach (IPAddress item in found)
            {
                if (item.AddressFamily == AddressFamily.InterNetwork)
                {
                    return item;
                }
            }

            if (found.Length > 0)
            {
                return found[0];
            }

            throw new ArgumentException("Не удалось определить адрес сервера: " + host);
        }

        void CloseSocket()
        {
            if (udp != null)
            {
                try
                {
                    udp.Close();
                }
                catch (Exception)
                {
                    // Сокет уже закрыт.
                }

                udp = null;
            }

            connected = false;
        }

        static void Raise(Action<string> handler, string text)
        {
            if (handler != null)
            {
                try
                {
                    handler(text);
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сетевой обмен.
                }
            }
        }

        static void Raise(Action handler)
        {
            if (handler != null)
            {
                try
                {
                    handler();
                }
                catch (Exception)
                {
                    // Ошибка интерфейса не должна ломать сетевой обмен.
                }
            }
        }

        public void Dispose()
        {
            Disconnect();
        }
    }
}
