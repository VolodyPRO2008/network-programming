using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Module5.Dice
{
    // Сетевой слой игры: получает значения костей у random.org.
    // Форма не знает, как идёт запрос, — она подписывается на события.
    public class RandomOrgClient
    {
        readonly string baseUrl;
        readonly string apiKey;

        public event Action<int[]> RollCompleted;
        public event Action<string> RollFailed;

        public RandomOrgClient(string baseUrl, string apiKey)
        {
            // random.org работает только по HTTPS, поэтому TLS включаем явно.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            this.baseUrl = (baseUrl == null || baseUrl.Trim().Length == 0)
                ? "https://www.random.org"
                : baseUrl.Trim().TrimEnd('/');
            this.apiKey = (apiKey == null) ? "" : apiKey.Trim();
        }

        // Настройки читаются из randomorg.txt рядом с программой.
        public static RandomOrgClient FromConfig()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "randomorg.txt");
            string key = "";
            string url = "";

            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string text = line.Trim();

                    if (text.Length == 0 || text.StartsWith("#"))
                    {
                        continue;
                    }

                    int split = text.IndexOf('=');
                    if (split <= 0)
                    {
                        continue;
                    }

                    string name = text.Substring(0, split).Trim().ToLowerInvariant();
                    string value = text.Substring(split + 1).Trim();

                    if (name == "key")
                    {
                        key = value;
                    }
                    else if (name == "url" && value.Length > 0)
                    {
                        url = value;
                    }
                }
            }

            if (url.Length == 0)
            {
                url = key.Length > 0 ? "https://api.random.org" : "https://www.random.org";
            }

            return new RandomOrgClient(url, key);
        }

        // Бросок выполняется в фоновом потоке, чтобы окно не замирало.
        public void RollAsync(int count)
        {
            int dice = Math.Max(1, Math.Min(10, count));
            Thread thread = new Thread(delegate() { Roll(dice); });
            thread.IsBackground = true;
            thread.Start();
        }

        void Roll(int count)
        {
            try
            {
                int[] values = apiKey.Length > 0 ? RollJsonRpc(count) : RollPublic(count);
                Action<int[]> handler = RollCompleted;

                if (handler != null)
                {
                    handler(values);
                }
            }
            catch (Exception ex)
            {
                Action<string> handler = RollFailed;

                if (handler != null)
                {
                    handler(ex.Message);
                }
            }
        }

        // Публичный endpoint: обычный GET, ключ не нужен.
        int[] RollPublic(int count)
        {
            string url = baseUrl + "/integers/?num=" + count +
                         "&min=1&max=6&col=1&base=10&format=plain&rnd=new";
            string text = Download(url);
            List<int> values = new List<int>();

            foreach (string line in text.Split('\n'))
            {
                int value;
                if (int.TryParse(line.Trim(), out value) && value >= 1 && value <= 6)
                {
                    values.Add(value);
                }
            }

            if (values.Count < count)
            {
                throw new InvalidOperationException("random.org вернул неполный ответ: " + Shorten(text));
            }

            return values.GetRange(0, count).ToArray();
        }

        // JSON-RPC: нужен ключ API, зато выше лимиты.
        int[] RollJsonRpc(int count)
        {
            string body = "{\"jsonrpc\":\"2.0\",\"method\":\"generateIntegers\"," +
                          "\"params\":{\"apiKey\":\"" + apiKey + "\",\"n\":" + count +
                          ",\"min\":1,\"max\":6,\"replacement\":true},\"id\":1}";
            string text = Post(baseUrl + "/json-rpc/4/invoke", body);

            Match match = Regex.Match(text, "\"data\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (!match.Success)
            {
                throw new InvalidOperationException("random.org: " + ErrorText(text));
            }

            List<int> values = new List<int>();

            foreach (string part in match.Groups[1].Value.Split(','))
            {
                int value;
                if (int.TryParse(part.Trim(), out value))
                {
                    values.Add(value);
                }
            }

            if (values.Count < count)
            {
                throw new InvalidOperationException("random.org вернул неполный ответ: " + Shorten(text));
            }

            return values.GetRange(0, count).ToArray();
        }

        static string Download(string url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "DiceGame/1.0 (homework)";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.KeepAlive = false;

            try
            {
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (WebException ex)
            {
                throw new InvalidOperationException(Describe(ex));
            }
        }

        static string Post(string url, string body)
        {
            byte[] data = Encoding.UTF8.GetBytes(body);
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "application/json";
            request.UserAgent = "DiceGame/1.0 (homework)";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.ContentLength = data.Length;

            try
            {
                using (Stream stream = request.GetRequestStream())
                {
                    stream.Write(data, 0, data.Length);
                }

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (WebException ex)
            {
                throw new InvalidOperationException(Describe(ex));
            }
        }

        static string Describe(WebException ex)
        {
            if (ex.Response == null)
            {
                return ex.Message;
            }

            try
            {
                using (Stream stream = ex.Response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return Shorten(reader.ReadToEnd());
                }
            }
            catch (Exception)
            {
                return ex.Message;
            }
        }

        static string ErrorText(string json)
        {
            Match match = Regex.Match(json, "\"message\"\\s*:\\s*\"([^\"]*)\"");

            return match.Success ? match.Groups[1].Value : Shorten(json);
        }

        static string Shorten(string text)
        {
            text = (text == null) ? "" : text.Trim().Replace("\r", " ").Replace("\n", " ");

            return text.Length > 200 ? text.Substring(0, 200) + "..." : text;
        }
    }
}
