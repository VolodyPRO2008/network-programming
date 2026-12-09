using System;
using System.Collections.Generic;
using System.Threading;

namespace Module5.Search
{
    // Поисковый робот: обходит страницы одного сайта и ищет заданный текст.
    // Работает в нескольких потоках; число потоков можно менять на ходу.
    public class Crawler
    {
        public event Action<SearchMatch> MatchFound;
        public event Action<string> Message;
        public event Action Finished;

        public const int MaxWorkers = 16;

        public string StopReason { get; private set; }

        public int PagesScanned
        {
            get { return pages; }
        }

        public int MatchCount
        {
            get { return matches; }
        }

        public bool IsRunning { get; private set; }

        public bool IsPaused
        {
            get { return !gate.IsSet; }
        }

        public int ThreadCount
        {
            get { return desired; }
        }

        public bool TimeExpired
        {
            get { return seconds > 0 && DateTime.UtcNow >= deadline; }
        }

        readonly object sync = new object();
        readonly Queue<string> queue = new Queue<string>();
        readonly HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly ManualResetEventSlim gate = new ManualResetEventSlim(true);
        readonly ManualResetEventSlim work = new ManualResetEventSlim(false);
        readonly bool[] slots = new bool[MaxWorkers];

        SearchLog log;
        string query;
        string host;
        int maxPages;
        int seconds;
        DateTime deadline;
        int desired;
        int live;
        int pending;
        int pages;
        int matches;

        public void Start(string url, string searchText, int maxPageCount, int secondsLimit, int threadCount, string logPath)
        {
            Uri startUri;

            if (!Uri.TryCreate(url, UriKind.Absolute, out startUri) ||
                (startUri.Scheme != Uri.UriSchemeHttp && startUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("Адрес сайта должен начинаться с http:// или https://");
            }

            if (searchText == null || searchText.Trim().Length == 0)
            {
                throw new ArgumentException("Введите текст для поиска.");
            }

            lock (sync)
            {
                if (IsRunning)
                {
                    throw new InvalidOperationException("Поиск уже идёт.");
                }

                queue.Clear();
                seen.Clear();
                pending = 0;
                pages = 0;
                matches = 0;
                live = 0;
                StopReason = null;
                work.Reset();
                gate.Set();

                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = false;
                }

                query = searchText.Trim();
                host = startUri.Host;
                maxPages = Math.Max(1, maxPageCount);
                seconds = Math.Max(0, secondsLimit);
                deadline = seconds > 0 ? DateTime.UtcNow.AddSeconds(seconds) : DateTime.MaxValue;
                desired = Math.Min(MaxWorkers, Math.Max(1, threadCount));
                log = new SearchLog(logPath);

                string start = startUri.GetLeftPart(UriPartial.Query);
                seen.Add(start);
                queue.Enqueue(start);
                work.Set();
                IsRunning = true;
            }

            log.Write("Поиск: «" + query + "» на сайте " + startUri + ".");
            log.Write("Страниц не больше " + maxPages + ", потоков " + desired +
                      ", лимит времени " + (seconds > 0 ? seconds + " с." : "не задан") + ".");
            Raise(Message, "Старт. Журнал: " + log.Path);

            EnsureWorkers();
        }

        public void Stop(string reason)
        {
            lock (sync)
            {
                if (!IsRunning)
                {
                    return;
                }

                if (string.IsNullOrEmpty(StopReason))
                {
                    StopReason = reason;
                }

                IsRunning = false;
            }

            gate.Set();
            work.Set();
        }

        public void Pause()
        {
            if (IsRunning)
            {
                gate.Reset();
            }
        }

        public void Resume()
        {
            gate.Set();
        }

        // Поднять или уменьшить число потоков во время поиска.
        public void SetThreadCount(int count)
        {
            desired = Math.Min(MaxWorkers, Math.Max(1, count));

            if (IsRunning)
            {
                EnsureWorkers();
            }
        }

        void EnsureWorkers()
        {
            lock (sync)
            {
                while (live < desired)
                {
                    int slot = FreeSlot();

                    if (slot < 0)
                    {
                        break;
                    }

                    slots[slot] = true;
                    live++;

                    Thread thread = new Thread(WorkerLoop);
                    thread.IsBackground = true;
                    thread.Start(slot);
                }
            }
        }

        int FreeSlot()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i])
                {
                    return i;
                }
            }

            return -1;
        }

        void WorkerLoop(object state)
        {
            int slot = (int)state;

            try
            {
                while (true)
                {
                    if (!IsRunning || slot >= desired)
                    {
                        break;
                    }

                    if (!gate.Wait(150))
                    {
                        continue;
                    }

                    string url;

                    if (!TryTake(out url))
                    {
                        if (NoWorkLeft())
                        {
                            break;
                        }

                        work.Wait(100);
                        work.Reset();
                        continue;
                    }

                    Process(url);
                }
            }
            catch (Exception ex)
            {
                Raise(Message, "Поток " + (slot + 1) + ": " + ex.Message);
            }
            finally
            {
                FinishWorker(slot);
            }
        }

        bool TryTake(out string url)
        {
            lock (sync)
            {
                if (queue.Count > 0)
                {
                    url = queue.Dequeue();
                    pending++;
                    return true;
                }

                url = null;
                return false;
            }
        }

        bool NoWorkLeft()
        {
            lock (sync)
            {
                return queue.Count == 0 && pending == 0;
            }
        }

        void Process(string url)
        {
            try
            {
                if (!IsRunning)
                {
                    return;
                }

                if (TimeExpired)
                {
                    Stop("истекло время");
                    return;
                }

                string html;
                string error;

                if (!PageLoader.TryDownload(url, out html, out error))
                {
                    Raise(Message, "Пропущена страница " + url + " (" + error + ")");
                    return;
                }

                Interlocked.Increment(ref pages);

                string text = HtmlTools.ToText(html);
                int index = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);

                if (index >= 0)
                {
                    int number = Interlocked.Increment(ref matches);

                    SearchMatch match = new SearchMatch();
                    match.Url = url;
                    match.Snippet = HtmlTools.Snippet(text, index, query.Length);

                    log.WriteMatch(number, match, html);
                    Raise(MatchFound, match);
                }

                EnqueueLinks(html, url);
            }
            finally
            {
                lock (sync)
                {
                    pending--;
                }
            }
        }

        void EnqueueLinks(string html, string pageUrl)
        {
            List<string> links = HtmlTools.ExtractLinks(html, pageUrl, host);

            foreach (string link in links)
            {
                lock (sync)
                {
                    if (!IsRunning || seen.Count >= maxPages)
                    {
                        return;
                    }

                    if (seen.Add(link))
                    {
                        queue.Enqueue(link);
                        work.Set();
                    }
                }
            }
        }

        void FinishWorker(int slot)
        {
            bool last;

            lock (sync)
            {
                slots[slot] = false;
                live--;
                last = live == 0;
            }

            if (!last)
            {
                return;
            }

            IsRunning = false;

            string reason = string.IsNullOrEmpty(StopReason) ? "поиск завершён" : StopReason;
            log.Write("=== Итог: страниц " + pages + ", совпадений " + matches + ", причина: " + reason + " ===");

            Raise(Finished);
        }

        static void Raise<T>(Action<T> handler, T value)
        {
            if (handler != null)
            {
                handler(value);
            }
        }

        static void Raise(Action handler)
        {
            if (handler != null)
            {
                handler();
            }
        }
    }
}
