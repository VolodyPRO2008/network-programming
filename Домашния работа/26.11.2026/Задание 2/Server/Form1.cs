using System;
using System.Drawing;
using System.Windows.Forms;

namespace Module3.Task2.Server
{
    public class Form1 : Form
    {
        private NumericUpDown portBox;
        private NumericUpDown maxQuotesBox;
        private Button startButton;
        private Button stopButton;
        private Label statusLabel;
        private TextBox logBox;

        private QuoteServer server;

        public Form1()
        {
            Text = "Задание 2. Сервер — лимит цитат";
            ClientSize = new Size(780, 540);
            MinimumSize = new Size(700, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(12, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 21001;
            portBox.Location = new Point(58, 13);
            portBox.Width = 80;

            Label maxQuotesLabel = new Label();
            maxQuotesLabel.Text = "Максимум цитат на клиента:";
            maxQuotesLabel.AutoSize = true;
            maxQuotesLabel.Location = new Point(180, 16);

            maxQuotesBox = new NumericUpDown();
            maxQuotesBox.Minimum = 1;
            maxQuotesBox.Maximum = 1000;
            maxQuotesBox.Value = 5;
            maxQuotesBox.Location = new Point(360, 13);
            maxQuotesBox.Width = 70;


            startButton = new Button();
            startButton.Text = "Запустить";
            startButton.Location = new Point(12, 48);
            startButton.Size = new Size(110, 27);
            startButton.Click += StartButton_Click;

            stopButton = new Button();
            stopButton.Text = "Остановить";
            stopButton.Location = new Point(130, 48);
            stopButton.Size = new Size(110, 27);
            stopButton.Enabled = false;
            stopButton.Click += StopButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Сервер не запущен";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(260, 54);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 84);
            logBox.Size = new Size(756, 444);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(maxQuotesLabel);
            Controls.Add(maxQuotesBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(statusLabel);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            QuoteServerOptions options = new QuoteServerOptions();
            options.Port = (int)portBox.Value;
    options.MaxQuotesPerClient = (int)maxQuotesBox.Value;

            server = new QuoteServer();
            server.Log += Server_Log;
            server.ClientConnected += Server_ClientConnected;
            server.ClientDisconnected += Server_ClientDisconnected;

            try
            {
                server.Start(options);

                startButton.Enabled = false;
                stopButton.Enabled = true;
                portBox.Enabled = false;
                UpdateStatus();
            }
            catch (Exception ex)
            {
                Log("Ошибка запуска: " + ex.Message);
            }
        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            if (server != null)
            {
                server.Stop();
                server = null;
            }

            startButton.Enabled = true;
            stopButton.Enabled = false;
            portBox.Enabled = true;
            UpdateStatus();
        }

        private void Server_Log(string text)
        {
            Log(text);
        }

        private void Server_ClientConnected(ClientSession session)
        {
            Post(delegate { UpdateStatus(); });
        }

        private void Server_ClientDisconnected(ClientSession session)
        {
            Post(delegate { UpdateStatus(); });
        }

        private void UpdateStatus()
        {
            if (server == null || !server.IsRunning)
            {
                statusLabel.Text = "Сервер не запущен";
            }
            else
            {
                statusLabel.Text = "Работает. Клиентов: " + server.ClientCount;
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (server != null)
            {
                server.Stop();
            }
        }

        private void Log(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Log), text);
                return;
            }

            logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine);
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
            }
        }
    }
}
