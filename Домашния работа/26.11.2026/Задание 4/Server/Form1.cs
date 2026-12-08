using System;
using System.Drawing;
using System.Windows.Forms;

namespace Module3.Task4.Server
{
    public class Form1 : Form
    {
        private NumericUpDown portBox;
        private TextBox userBox;
        private TextBox passBox;
        private Button startButton;
        private Button stopButton;
        private Label statusLabel;
        private TextBox logBox;

        private QuoteServer server;

        public Form1()
        {
            Text = "Задание 4. Сервер — вход по паролю";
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
            portBox.Value = 21003;
            portBox.Location = new Point(58, 13);
            portBox.Width = 80;

            Label userLabel = new Label();
            userLabel.Text = "Имя пользователя:";
            userLabel.AutoSize = true;
            userLabel.Location = new Point(180, 16);

            userBox = new TextBox();
            userBox.Text = "student";
            userBox.Location = new Point(305, 13);
            userBox.Width = 110;

            Label passLabel = new Label();
            passLabel.Text = "Пароль:";
            passLabel.AutoSize = true;
            passLabel.Location = new Point(435, 16);

            passBox = new TextBox();
            passBox.Text = "12345";
            passBox.UseSystemPasswordChar = true;
            passBox.Location = new Point(495, 13);
            passBox.Width = 110;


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
            Controls.Add(userLabel);
            Controls.Add(userBox);
            Controls.Add(passLabel);
            Controls.Add(passBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(statusLabel);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
    if (userBox.Text.Trim().Length == 0 || passBox.Text.Length == 0)
    {
        Log("Введите имя пользователя и пароль.");
        return;
    }

            QuoteServerOptions options = new QuoteServerOptions();
            options.Port = (int)portBox.Value;
    options.RequireAuth = true;
    options.UserName = userBox.Text.Trim();
    options.Password = passBox.Text;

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
