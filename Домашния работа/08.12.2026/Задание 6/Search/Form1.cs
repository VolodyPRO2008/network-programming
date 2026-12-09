using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Module5.Search
{
    public class Form1 : Form
    {
        private TextBox urlBox;
        private TextBox queryBox;
        private NumericUpDown pagesBox;
        private NumericUpDown secondsBox;
        private Button startButton;
        private Button stopButton;
        private Button pauseButton;
        private Button restartButton;
        private NumericUpDown threadsBox;
        private Label statusLabel;
        private ListView resultsBox;
        private TextBox logBox;

        private Crawler crawler;
        private Timer limitTimer;

        public Form1()
        {
            Text = "Задание 6. Поиск с управлением потоками";
            ClientSize = new Size(720, 560);
            MinimumSize = new Size(640, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label urlLabel = new Label();
            urlLabel.Text = "Адрес сайта:";
            urlLabel.AutoSize = true;
            urlLabel.Location = new Point(12, 18);

            urlBox = new TextBox();
            urlBox.Name = "urlBox";
            urlBox.AccessibleName = "urlBox";
            urlBox.Location = new Point(100, 15);
            urlBox.Width = 320;

            Label queryLabel = new Label();
            queryLabel.Text = "Искать:";
            queryLabel.AutoSize = true;
            queryLabel.Location = new Point(434, 18);

            queryBox = new TextBox();
            queryBox.Name = "queryBox";
            queryBox.AccessibleName = "queryBox";
            queryBox.Location = new Point(490, 15);
            queryBox.Width = 216;

            Label pagesLabel = new Label();
            pagesLabel.Text = "Страниц:";
            pagesLabel.AutoSize = true;
            pagesLabel.Location = new Point(12, 50);

            pagesBox = new NumericUpDown();
            pagesBox.Name = "pagesBox";
            pagesBox.AccessibleName = "pagesBox";
            pagesBox.Minimum = 1;
            pagesBox.Maximum = 500;
            pagesBox.Value = 30;
            pagesBox.Location = new Point(78, 47);
            pagesBox.Width = 58;

            Label secondsLabel = new Label();
            secondsLabel.Text = "Лимит, с:";
            secondsLabel.AutoSize = true;
            secondsLabel.Location = new Point(160, 50);

            secondsBox = new NumericUpDown();
            secondsBox.Name = "secondsBox";
            secondsBox.AccessibleName = "secondsBox";
            secondsBox.Minimum = 0;
            secondsBox.Maximum = 3600;
            secondsBox.Value = 0;
            secondsBox.Location = new Point(228, 47);
            secondsBox.Width = 58;

            Label threadsLabel = new Label();
            threadsLabel.Text = "Потоков:";
            threadsLabel.AutoSize = true;
            threadsLabel.Location = new Point(306, 50);

            threadsBox = new NumericUpDown();
            threadsBox.Name = "threadsBox";
            threadsBox.AccessibleName = "threadsBox";
            threadsBox.Minimum = 1;
            threadsBox.Maximum = Crawler.MaxWorkers;
            threadsBox.Value = 4;
            threadsBox.Location = new Point(372, 47);
            threadsBox.Width = 52;
            threadsBox.Enabled = false;
            threadsBox.ValueChanged += ThreadsBox_ValueChanged;

            startButton = new Button();
            startButton.Text = "Начать поиск";
            startButton.Location = new Point(12, 78);
            startButton.Size = new Size(150, 30);
            startButton.Click += StartButton_Click;

            stopButton = new Button();
            stopButton.Text = "Остановить";
            stopButton.Location = new Point(174, 78);
            stopButton.Size = new Size(110, 30);
            stopButton.Enabled = false;
            stopButton.Click += StopButton_Click;

            pauseButton = new Button();
            pauseButton.Text = "Пауза";
            pauseButton.Location = new Point(300, 78);
            pauseButton.Size = new Size(120, 30);
            pauseButton.Enabled = false;
            pauseButton.Click += PauseButton_Click;

            restartButton = new Button();
            restartButton.Text = "Начать заново";
            restartButton.Location = new Point(434, 78);
            restartButton.Size = new Size(140, 30);
            restartButton.Click += RestartButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Укажите адрес сайта и текст для поиска.";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 118);

            resultsBox = new ListView();
            resultsBox.View = View.Details;
            resultsBox.FullRowSelect = true;
            resultsBox.GridLines = true;
            resultsBox.Location = new Point(12, 144);
            resultsBox.Size = new Size(696, 244);
            resultsBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            resultsBox.Columns.Add("Адрес страницы", 380);
            resultsBox.Columns.Add("Фрагмент", 292);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 398);
            logBox.Size = new Size(696, 150);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(urlLabel);
            Controls.Add(urlBox);
            Controls.Add(queryLabel);
            Controls.Add(queryBox);
            Controls.Add(pagesLabel);
            Controls.Add(pagesBox);
            Controls.Add(secondsLabel);
            Controls.Add(secondsBox);
            Controls.Add(threadsLabel);
            Controls.Add(threadsBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(pauseButton);
            Controls.Add(restartButton);
            Controls.Add(statusLabel);
            Controls.Add(resultsBox);
            Controls.Add(logBox);

            AcceptButton = startButton;

            limitTimer = new Timer();
            limitTimer.Interval = 500;
            limitTimer.Tick += LimitTimer_Tick;

            LoadDefaults();
            Log("Совпадения записываются в search_log.txt рядом с программой.");
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            StartSearch();
        }

        private void StartSearch()
        {
            string url = urlBox.Text.Trim();
            string query = queryBox.Text.Trim();

            if (url.Length == 0 || query.Length == 0)
            {
                Log("Укажите адрес сайта и текст для поиска.");
                return;
            }

            string logPath = Path.Combine(OutputFolder.Resolve(), "search_log.txt");

            Crawler search = new Crawler();
            search.MatchFound += delegate(SearchMatch match) { if (crawler == search) Post(delegate { AddMatch(match); }); };
            search.Message += delegate(string text) { if (crawler == search) Post(delegate { Log(text); }); };
            search.Finished += delegate { if (crawler == search) Post(delegate { FinishSearch(search); }); };
            crawler = search;

            resultsBox.Items.Clear();
            logBox.Clear();

            try
            {
                search.Start(url, query, (int)pagesBox.Value, (int)secondsBox.Value, (int)threadsBox.Value, logPath);
            }
            catch (Exception ex)
            {
                Log("Не удалось начать поиск: " + ex.Message);
                return;
            }

            statusLabel.Text = "Идёт поиск...";
            startButton.Enabled = false;
            stopButton.Enabled = true;
            pauseButton.Enabled = true;
            pauseButton.Text = "Пауза";
            threadsBox.Enabled = true;
            limitTimer.Start();

        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            if (crawler != null && crawler.IsRunning)
            {
                crawler.Stop("остановлено пользователем");
                statusLabel.Text = "Останавливаю поиск...";
            }
        }
        private void PauseButton_Click(object sender, EventArgs e)
        {
            if (crawler == null || !crawler.IsRunning)
            {
                return;
            }

            if (crawler.IsPaused)
            {
                crawler.Resume();
                pauseButton.Text = "Пауза";
                statusLabel.Text = "Поиск продолжается...";
            }
            else
            {
                crawler.Pause();
                pauseButton.Text = "Продолжить";
                statusLabel.Text = "Пауза. Нажмите «Продолжить».";
            }
        }

        private void RestartButton_Click(object sender, EventArgs e)
        {
            if (crawler != null && crawler.IsRunning)
            {
                crawler.Stop("перезапуск");
            }

            StartSearch();
        }

        private void ThreadsBox_ValueChanged(object sender, EventArgs e)
        {
            if (crawler != null && crawler.IsRunning)
            {
                crawler.SetThreadCount((int)threadsBox.Value);
                Log("Теперь потоков: " + threadsBox.Value + ".");
            }
        }

        private void AddMatch(SearchMatch match)
        {
            ListViewItem item = new ListViewItem(match.Url);
            item.SubItems.Add(match.Snippet);
            resultsBox.Items.Add(item);
            Log("Найдено: " + match.Url);
        }

        private void FinishSearch(Crawler search)
        {
            startButton.Enabled = true;
            stopButton.Enabled = false;
            pauseButton.Enabled = false;
            pauseButton.Text = "Пауза";
            threadsBox.Enabled = false;
            limitTimer.Stop();

            string text = "Поиск завершён";
            string reason = search.StopReason;

            if (reason == "истекло время")
            {
                text = "Поиск остановлен по времени";
            }
            else if (reason == "остановлено пользователем")
            {
                text = "Поиск остановлен пользователем";
            }
            else if (reason == "перезапуск")
            {
                text = "Поиск перезапущен";
            }

            statusLabel.Text = text + ": страниц " + search.PagesScanned + ", совпадений " + search.MatchCount + ".";
            Log(statusLabel.Text + " Результаты сохранены в журнале.");
        }
        private void LimitTimer_Tick(object sender, EventArgs e)
        {
            if (crawler != null && crawler.IsRunning && crawler.TimeExpired)
            {
                crawler.Stop("истекло время");
                statusLabel.Text = "Время истекло, останавливаю поиск...";
            }
        }

        private void LoadDefaults()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "search.txt");

            if (!File.Exists(path))
            {
                return;
            }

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

                if (name == "url" && value.Length > 0)
                {
                    urlBox.Text = value;
                }
                else if (name == "query")
                {
                    queryBox.Text = value;
                }
                else if (name == "maxpages")
                {
                    int number;
                    if (int.TryParse(value, out number))
                    {
                        pagesBox.Value = Math.Max(pagesBox.Minimum, Math.Min(pagesBox.Maximum, number));
                    }
                }
                else if (name == "seconds")
                {
                    int number;
                    if (int.TryParse(value, out number))
                    {
                        secondsBox.Value = Math.Max(secondsBox.Minimum, Math.Min(secondsBox.Maximum, number));
                    }
                }
                else if (name == "threads")
                {
                    int number;
                    if (int.TryParse(value, out number))
                    {
                        threadsBox.Value = Math.Max(threadsBox.Minimum, Math.Min(threadsBox.Maximum, number));
                    }
                }

            }
        }

        private void Log(string text)
        {
            logBox.AppendText(text + Environment.NewLine);
        }

        private void Post(Action action)
        {
            if (IsDisposed)
            {
                return;
            }

            try
            {
                BeginInvoke(action);
            }
            catch (Exception)
            {
                // Окно уже закрывается.
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (crawler != null && crawler.IsRunning)
            {
                crawler.Stop("окно закрыто");
            }
            if (limitTimer != null)
            {
                limitTimer.Stop();
            }

            base.OnFormClosing(e);
        }
    }
}
