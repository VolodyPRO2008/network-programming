using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Practical.Price;

namespace Practical.Task5.Server
{
    // Оконный интерфейс управления UDP-сервером (задание 5).
    // Сетевой слой находится в PriceServer; форма только показывает
    // клиентов и передаёт команды запуска, остановки и отключения.
    public class Form1 : Form
    {
        NumericUpDown portBox;
        NumericUpDown maxClientsBox;
        NumericUpDown timeoutBox;
        NumericUpDown limitBox;
        NumericUpDown windowBox;

        Button startButton;
        Button stopButton;
        Button kickButton;
        Button refreshButton;
        Button clearButton;
        Button openLogButton;

        ListView clientsView;
        TextBox logBox;
        Label statusLabel;
        Label logPathLabel;

        PriceServer server;
        ServerSettings partsSource;
        Timer refreshTimer;
        ServerLog fileLog;

        public Form1()
        {
            Text = "Задание 5. UDP-сервер цен: управление и журнал";
            ClientSize = new Size(800, 640);
            MinimumSize = new Size(760, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            partsSource = ServerSettings.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server.txt"));

            BuildInterface();
            LoadSettings();
            UpdateButtons();

            refreshTimer = new Timer();
            refreshTimer.Interval = 1000;
            refreshTimer.Tick += RefreshTimer_Tick;
            refreshTimer.Start();
        }

        void BuildInterface()
        {
            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(12, 18);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Location = new Point(62, 15);
            portBox.Width = 70;

            Label clientsLabel = new Label();
            clientsLabel.Text = "Клиентов:";
            clientsLabel.AutoSize = true;
            clientsLabel.Location = new Point(150, 18);

            maxClientsBox = new NumericUpDown();
            maxClientsBox.Minimum = 0;
            maxClientsBox.Maximum = 1000;
            maxClientsBox.Location = new Point(228, 15);
            maxClientsBox.Width = 60;

            Label timeoutLabel = new Label();
            timeoutLabel.Text = "Неактивность, с:";
            timeoutLabel.AutoSize = true;
            timeoutLabel.Location = new Point(310, 18);

            timeoutBox = new NumericUpDown();
            timeoutBox.Minimum = 0;
            timeoutBox.Maximum = 86400;
            timeoutBox.Location = new Point(430, 15);
            timeoutBox.Width = 80;

            Label limitLabel = new Label();
            limitLabel.Text = "Запросов на клиента:";
            limitLabel.AutoSize = true;
            limitLabel.Location = new Point(12, 50);

            limitBox = new NumericUpDown();
            limitBox.Minimum = 0;
            limitBox.Maximum = 100000;
            limitBox.Location = new Point(160, 47);
            limitBox.Width = 70;

            Label windowLabel = new Label();
            windowLabel.Text = "за период, с:";
            windowLabel.AutoSize = true;
            windowLabel.Location = new Point(248, 50);

            windowBox = new NumericUpDown();
            windowBox.Minimum = 1;
            windowBox.Maximum = 86400;
            windowBox.Location = new Point(340, 47);
            windowBox.Width = 80;

            startButton = new Button();
            startButton.Text = "Запустить сервер";
            startButton.Location = new Point(12, 78);
            startButton.Size = new Size(150, 30);
            startButton.Click += StartButton_Click;

            stopButton = new Button();
            stopButton.Text = "Остановить";
            stopButton.Location = new Point(174, 78);
            stopButton.Size = new Size(120, 30);
            stopButton.Click += StopButton_Click;

            kickButton = new Button();
            kickButton.Text = "Отключить клиента";
            kickButton.Location = new Point(306, 78);
            kickButton.Size = new Size(150, 30);
            kickButton.Click += KickButton_Click;

            refreshButton = new Button();
            refreshButton.Text = "Обновить";
            refreshButton.Location = new Point(468, 78);
            refreshButton.Size = new Size(100, 30);
            refreshButton.Click += RefreshButton_Click;

            clearButton = new Button();
            clearButton.Text = "Очистить журнал";
            clearButton.Location = new Point(580, 78);
            clearButton.Size = new Size(130, 30);
            clearButton.Click += ClearButton_Click;

            openLogButton = new Button();
            openLogButton.Text = "Открыть журнал";
            openLogButton.Location = new Point(718, 78);
            openLogButton.Size = new Size(120, 30);
            openLogButton.Click += OpenLogButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Сервер не запущен.";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 116);

            logPathLabel = new Label();
            logPathLabel.Text = "Журнал: будет создан при запуске сервера.";
            logPathLabel.AutoSize = true;
            logPathLabel.Location = new Point(12, 138);

            clientsView = new ListView();
            clientsView.View = View.Details;
            clientsView.FullRowSelect = true;
            clientsView.GridLines = true;
            clientsView.HideSelection = false;
            clientsView.Location = new Point(12, 162);
            clientsView.Size = new Size(776, 210);
            clientsView.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            clientsView.Columns.Add("Клиент", 150);
            clientsView.Columns.Add("Адрес", 170);
            clientsView.Columns.Add("Подключён", 90);
            clientsView.Columns.Add("Активность", 90);
            clientsView.Columns.Add("Запросов", 80);
            clientsView.Columns.Add("Цен", 70);
            clientsView.DoubleClick += KickButton_Click;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 384);
            logBox.Size = new Size(776, 244);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(clientsLabel);
            Controls.Add(maxClientsBox);
            Controls.Add(timeoutLabel);
            Controls.Add(timeoutBox);
            Controls.Add(limitLabel);
            Controls.Add(limitBox);
            Controls.Add(windowLabel);
            Controls.Add(windowBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(kickButton);
            Controls.Add(refreshButton);
            Controls.Add(clearButton);
            Controls.Add(openLogButton);

            Controls.Add(statusLabel);
            Controls.Add(logPathLabel);
            Controls.Add(clientsView);
            Controls.Add(logBox);
        }

        void LoadSettings()
        {
            portBox.Value = Clamp(partsSource.Port, portBox.Minimum, portBox.Maximum);
            maxClientsBox.Value = Clamp(partsSource.MaxClients, maxClientsBox.Minimum, maxClientsBox.Maximum);
            timeoutBox.Value = Clamp(partsSource.InactivitySeconds, timeoutBox.Minimum, timeoutBox.Maximum);
            limitBox.Value = Clamp(partsSource.RateLimit, limitBox.Minimum, limitBox.Maximum);
            windowBox.Value = Clamp(partsSource.RateWindowSeconds, windowBox.Minimum, windowBox.Maximum);
        }

        static decimal Clamp(int value, decimal minimum, decimal maximum)
        {
            return Math.Min(maximum, Math.Max(minimum, value));
        }

        void StartButton_Click(object sender, EventArgs e)
        {
            if (server != null)
            {
                return;
            }

            ServerSettings settings = new ServerSettings();
            settings.Port = (int)portBox.Value;
            settings.MaxClients = (int)maxClientsBox.Value;
            settings.InactivitySeconds = (int)timeoutBox.Value;
            settings.RateLimit = (int)limitBox.Value;
            settings.RateWindowSeconds = (int)windowBox.Value;
            settings.Parts.Clear();
            settings.Parts.AddRange(partsSource.Parts);

            PriceServer newServer = new PriceServer(settings);
            newServer.Message += Server_Message;
            newServer.ClientConnected += Server_ClientConnected;
            newServer.ClientDisconnected += Server_ClientDisconnected;
            newServer.ClientsChanged += Server_ClientsChanged;

            server = newServer;

            try
            {
                newServer.Start();
            }
            catch (Exception ex)
            {
                server = null;
                Append("Не удалось запустить сервер: " + ex.Message);
                statusLabel.Text = "Сервер не запущен.";
                UpdateButtons();
                return;
            }


            try
            {
                string folder = OutputFolder.Resolve();
                fileLog = new ServerLog(Path.Combine(folder, "server_log.txt"));
                fileLog.WriteRaw("=== Сервер запущен: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") +
                                 ", порт " + settings.Port + " ===");
                fileLog.WriteRaw("Ограничения: " + settings.LimitsText());
                fileLog.WriteRaw("Детали: " + PartsLine(settings));
                logPathLabel.Text = "Журнал: " + fileLog.Path;
            }
            catch (Exception ex)
            {
                Append("Журнал в файл недоступен: " + ex.Message);
            }

            statusLabel.Text = "Сервер работает на порту " + settings.Port + ".";

            UpdateButtons();
            RefreshClients();
        }

        void StopButton_Click(object sender, EventArgs e)
        {
            StopServer();
        }

        void StopServer()
        {
            if (server != null)
            {
                if (fileLog != null)
                {
                    fileLog.WriteRaw("=== Сервер остановлен: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + " ===");
                }

                server.Stop();
                server = null;
            }

            clientsView.Items.Clear();
            statusLabel.Text = "Сервер остановлен.";
            fileLog = null;

            UpdateButtons();
        }

        void KickButton_Click(object sender, EventArgs e)
        {
            if (server == null)
            {
                Append("Сервер не запущен.");
                return;
            }

            if (clientsView.SelectedItems.Count == 0)
            {
                Append("Выберите клиента в списке.");
                return;
            }

            string id = clientsView.SelectedItems[0].Tag as string;

            if (id != null)
            {
                server.Kick(id);
                RefreshClients();
            }
        }

        void RefreshButton_Click(object sender, EventArgs e)
        {
            RefreshClients();
        }

        void ClearButton_Click(object sender, EventArgs e)
        {
            logBox.Clear();
        }

        void OpenLogButton_Click(object sender, EventArgs e)
        {
            string path = fileLog != null
                ? fileLog.Path
                : Path.Combine(OutputFolder.Resolve(), "server_log.txt");

            try
            {
                if (File.Exists(path))
                {
                    Process.Start("explorer.exe", "/select,\"" + path + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(path) + "\"");
                }
            }
            catch (Exception ex)
            {
                Append("Не удалось открыть папку журнала: " + ex.Message);
            }
        }

        void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (server != null)
            {
                RefreshClients();
            }
        }

        void RefreshClients()
        {
            if (server == null)
            {
                clientsView.Items.Clear();
                return;
            }

            string selected = null;

            if (clientsView.SelectedItems.Count > 0)
            {
                selected = clientsView.SelectedItems[0].Tag as string;
            }

            var clients = server.GetClients();

            clientsView.BeginUpdate();

            try
            {
                clientsView.Items.Clear();

                foreach (ClientInfo client in clients)
                {
                    ListViewItem item = new ListViewItem(client.Id);
                    item.SubItems.Add(client.EndPoint);
                    item.SubItems.Add(client.ConnectedAt.ToString("HH:mm:ss"));
                    item.SubItems.Add(client.LastActivity.ToString("HH:mm:ss"));
                    item.SubItems.Add(client.TotalRequests.ToString());
                    item.SubItems.Add(client.PriceRequests.ToString());
                    item.Tag = client.Id;

                    if (selected != null && string.Equals(selected, client.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        item.Selected = true;
                    }

                    clientsView.Items.Add(item);
                }
            }
            finally
            {
                clientsView.EndUpdate();
            }

            statusLabel.Text = "Сервер работает. Клиентов: " + clients.Count + ".";
        }

        void Server_Message(string text)
        {
            Post(delegate
            {
                Append(text);

                if (fileLog != null)
                {
                    fileLog.WriteLine(text);
                }

            });
        }

        void Server_ClientConnected(ClientInfo client)
        {
            Post(delegate { RefreshClients(); });
        }

        void Server_ClientDisconnected(ClientInfo client)
        {
            Post(delegate { RefreshClients(); });
        }

        void Server_ClientsChanged()
        {
            Post(delegate { RefreshClients(); });
        }

        void UpdateButtons()
        {
            bool running = server != null;

            startButton.Enabled = !running;
            stopButton.Enabled = running;
            kickButton.Enabled = running;
            refreshButton.Enabled = running;

            portBox.Enabled = !running;
            maxClientsBox.Enabled = !running;
            timeoutBox.Enabled = !running;
            limitBox.Enabled = !running;
            windowBox.Enabled = !running;
        }

        void Append(string text)
        {
            logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine);
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
        }

        void Post(Action action)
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
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
            }

            StopServer();
            base.OnFormClosing(e);
        }
    }
}
