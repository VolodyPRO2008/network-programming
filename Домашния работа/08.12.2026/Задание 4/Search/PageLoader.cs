using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Module5.Search
{
    // Загрузка страницы по HTTP. Возвращает текст или причину ошибки.
    public static class PageLoader
    {
        public const int MaxPageBytes = 2 * 1024 * 1024;

        static readonly Regex CharsetRegex = new Regex(@"charset\s*=\s*[""']?([^""';\s]+)", RegexOptions.IgnoreCase);

        public static bool TryDownload(string url, out string html, out string error)
        {
            html = null;
            error = null;

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.UserAgent = "SiteSearch/1.0 (homework)";
                request.Timeout = 10000;
                request.ReadWriteTimeout = 10000;
                request.AllowAutoRedirect = true;
                request.MaximumAutomaticRedirections = 5;
                request.KeepAlive = false;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                {
                    byte[] buffer = new byte[81920];

                    using (MemoryStream memory = new MemoryStream())
                    {
                        int read;

                        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            memory.Write(buffer, 0, read);

                            if (memory.Length >= MaxPageBytes)
                            {
                                break;
                            }
                        }

                        html = Decode(memory.ToArray(), response.CharacterSet, response.ContentType);
                    }
                }

                return true;
            }
            catch (WebException ex)
            {
                error = ex.Status + ": " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        static string Decode(byte[] data, string characterSet, string contentType)
        {
            string charset = characterSet;

            if (string.IsNullOrEmpty(charset) && !string.IsNullOrEmpty(contentType))
            {
                Match match = CharsetRegex.Match(contentType);

                if (match.Success)
                {
                    charset = match.Groups[1].Value;
                }
            }

            if (!string.IsNullOrEmpty(charset))
            {
                try
                {
                    return Encoding.GetEncoding(charset).GetString(data);
                }
                catch (ArgumentException)
                {
                    // Неизвестная кодировка — читаем как UTF-8.
                }
            }

            return Encoding.UTF8.GetString(data);
        }
    }
}
