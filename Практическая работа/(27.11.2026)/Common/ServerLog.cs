using System;
using System.IO;
using System.Text;

namespace Practical.Price
{
    // Журнал сервера: каждая запись сразу дописывается в файл,
    // поэтому сведения не теряются при остановке сервера.
    public class ServerLog
    {
        readonly object sync = new object();
        readonly string path;
        readonly UTF8Encoding encoding = new UTF8Encoding(false);

        public string Path
        {
            get { return path; }
        }

        public ServerLog(string path)
        {
            this.path = path;
        }

        public void WriteLine(string text)
        {
            WriteRaw("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
        }

        public void WriteRaw(string text)
        {
            lock (sync)
            {
                try
                {
                    File.AppendAllText(path, text + Environment.NewLine, encoding);
                }
                catch (Exception)
                {
                    // Если файл внезапно стал недоступен, сервер продолжает работу.
                }
            }
        }
    }
}
