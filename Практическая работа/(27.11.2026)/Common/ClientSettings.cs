using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Practical.Price
{
    // Настройки клиента. Читаются из client.txt рядом с программой;
    // адрес, порт и имя можно переопределить аргументами командной строки.
    public class ClientSettings
    {
        public string Host = "127.0.0.1";
        public int Port = 23000;
        public string ClientId = Environment.MachineName + "-1";

        public static ClientSettings Load(string path)
        {
            ClientSettings settings = new ClientSettings();

            if (!File.Exists(path))
            {
                return settings;
            }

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

                if (key == "host" && value.Length > 0)
                {
                    settings.Host = value;
                }
                else if (key == "port")
                {
                    int port;
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out port))
                    {
                        settings.Port = port;
                    }
                }
                else if (key == "id" && value.Length > 0)
                {
                    settings.ClientId = value;
                }
            }

            return settings;
        }

        public static void ApplyArgs(ClientSettings settings, string[] args)
        {
            if (args == null)
            {
                return;
            }

            if (args.Length > 0 && args[0].Trim().Length > 0)
            {
                settings.Host = args[0].Trim();
            }

            if (args.Length > 1)
            {
                int port;
                if (int.TryParse(args[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port))
                {
                    settings.Port = port;
                }
            }

            if (args.Length > 2 && args[2].Trim().Length > 0)
            {
                settings.ClientId = args[2].Trim();
            }
        }
    }
}
