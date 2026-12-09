using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Practical.Price
{
    public class PartInfo
    {
        public string Name;
        public decimal Price;

        public PartInfo(string name, decimal price)
        {
            Name = name;
            Price = price;
        }
    }

    // Настройки UDP-сервера. Читаются из server.txt рядом с программой.
    public class ServerSettings
    {
        public int Port = 23000;
        public int MaxClients = 0;          // 0 — без ограничения
        public int InactivitySeconds = 0;   // 0 — не отключать
        public int RateLimit = 0;           // 0 — без ограничения
        public int RateWindowSeconds = 3600;

        public readonly List<PartInfo> Parts = new List<PartInfo>();

        public ServerSettings()
        {
            AddDefaultParts();
        }

        // Запасной список, если файл настроек отсутствует или пуст.
        public void AddDefaultParts()
        {
            Parts.Clear();
            Parts.Add(new PartInfo("Процессор", 25000m));
            Parts.Add(new PartInfo("Видеокарта", 85000m));
            Parts.Add(new PartInfo("Материнская плата", 12000m));
            Parts.Add(new PartInfo("Оперативная память", 6500m));
            Parts.Add(new PartInfo("SSD-накопитель", 8000m));
            Parts.Add(new PartInfo("Блок питания", 5000m));
            Parts.Add(new PartInfo("Корпус", 3500m));
            Parts.Add(new PartInfo("Монитор", 18000m));
            Parts.Add(new PartInfo("Кулер", 2500m));
            Parts.Add(new PartInfo("Клавиатура", 3000m));
        }

        public static ServerSettings Load(string path)
        {
            ServerSettings settings = new ServerSettings();

            if (!File.Exists(path))
            {
                return settings;
            }

            List<PartInfo> loadedParts = new List<PartInfo>();
            bool anyPart = false;

            foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = rawLine.Trim();

                if (line.Length == 0 || line.StartsWith("#"))
                {
                    continue;
                }

                int equals = line.IndexOf('=');

                if (equals <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, equals).Trim().ToLowerInvariant();
                string value = line.Substring(equals + 1).Trim();

                if (key == "port")
                {
                    settings.Port = ParseInt(value, settings.Port);
                }
                else if (key == "maxclients")
                {
                    settings.MaxClients = ParseInt(value, settings.MaxClients);
                }
                else if (key == "timeout")
                {
                    settings.InactivitySeconds = ParseInt(value, settings.InactivitySeconds);
                }
                else if (key == "limit")
                {
                    settings.RateLimit = ParseInt(value, settings.RateLimit);
                }
                else if (key == "window")
                {
                    settings.RateWindowSeconds = ParseInt(value, settings.RateWindowSeconds);
                }
                else if (key == "part")
                {
                    int colon = value.IndexOf(':');

                    if (colon > 0)
                    {
                        string name = value.Substring(0, colon).Trim();
                        decimal price;

                        if (name.Length > 0 &&
                            decimal.TryParse(value.Substring(colon + 1).Trim(),
                                             NumberStyles.Number,
                                             CultureInfo.InvariantCulture,
                                             out price))
                        {
                            loadedParts.Add(new PartInfo(name, price));
                            anyPart = true;
                        }
                    }
                }
            }

            if (anyPart)
            {
                settings.Parts.Clear();
                settings.Parts.AddRange(loadedParts);
            }

            return settings;
        }

        static int ParseInt(string text, int fallback)
        {
            int value;
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? value
                : fallback;
        }

        public PartInfo FindPart(string name)
        {
            if (name == null)
            {
                return null;
            }

            string wanted = name.Trim();

            foreach (PartInfo part in Parts)
            {
                if (string.Equals(part.Name, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return part;
                }
            }

            return null;
        }

        public string LimitsText()
        {
            string clients = MaxClients > 0 ? "не больше " + MaxClients : "без ограничения";
            string timeout = InactivitySeconds > 0 ? InactivitySeconds + " с" : "выключено";
            string rate = RateLimit > 0
                ? RateLimit + " запросов за " + RateWindowSeconds + " с"
                : "без ограничения";

            return "Клиентов: " + clients + "; неактивность: " + timeout + "; лимит запросов: " + rate + ".";
        }
    }
}
