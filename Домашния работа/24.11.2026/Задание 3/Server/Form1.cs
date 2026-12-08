using System;
using System.Drawing;
using System.Windows.Forms;

namespace Homework.Task3.Server
{
    public class Form1 : Form
    {
        private const int MaxAutoMessages = 8;

        private NumericUpDown portBox;
        private Button startButton;
        private Button stopButton;
        private ComboBox modeBox;
        private TextBox logBox;
        private TextBox inputBox;
        private Button sendButton;

        private ChatServer server = new ChatServer();
        private Timer autoTimer = new Timer();
        private int autoSent;

        private bool IsComputerMode
        {
            get { return modeBox.SelectedIndex == 1; }
        }

        public Form1()
        {
            Text = "Задание 3. Сервер — чат";
            ClientSize = new Size(720, 520);
            MinimumSize = new Size(620, 460);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(12, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 20002;
            portBox.Location = new Point(58, 13);
            portBox.Width = 80;

            startButton = new Button();
            startButton.Text = "Запустить";
            startButton.Location = new Point(148, 11);
            startButton.Size = new Size(100, 27);
            startButton.Click += StartButton_Click;

            stopButton = new Button();
            stopButton.Text = "Остановить";
            stopButton.Location = new Point(256, 11);
            stopButton.Size = new Size(100, 27);
            stopButton.Enabled = false;
            stopButton.Click += StopButton_Click;

            Label modeLabel = new Label();
            modeLabel.Text = "Режим сервера:";
            modeLabel.AutoSize = true;
            modeLabel.Location = new Point(380, 16);

            modeBox = new ComboBox();
            modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            modeBox.Location = new Point(490, 13);
            modeBox.Width = 140;
            modeBox.Items.Add("Человек");
            modeBox.Items.Add("Компьютер");
            modeBox.SelectedIndex = 0;
            modeBox.SelectedIndexChanged += ModeBox_SelectedIndexChanged;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 48);
            logBox.Size = new Size(696, 380);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            inputBox = new TextBox();
            inputBox.Location = new Point(12, 440);
            inputBox.Size = new Size(566, 27);
            inputBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            inputBox.Enabled = false;
            inputBox.KeyDown += InputBox_KeyDown;

            sendButton = new Button();
            sendButton.Text = "Отправить";
            sendButton.Location = new Point(588, 438);
            sendButton.Size = new Size(120, 27);
            sendButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            sendButton.Enabled = false;
            sendButton.Click += SendButton_Click;

            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(modeLabel);
            Controls.Add(modeBox);
            Controls.Add(logBox);
            Controls.Add(inputBox);
            Controls.Add(sendButton);

            autoTimer.Interval = 2000;
            autoTimer.Tick += AutoTimer_Tick;

            server.ClientConnected += Server_ClientConnected;
            server.MessageReceived += Server_MessageReceived;
            server.ClientDisconnected += Server_ClientDisconnected;

            FormClosing += Form1_FormClosing;
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            try
            {
                server.Start((int)portBox.Value);
                Log("Сервер запущен на порту " + portBox.Value + ". Ожидание клиента...");
                startButton.Enabled = false;
                stopButton.Enabled = true;
                portBox.Enabled = false;
            }
            catch (Exception ex)
            {
                Log("Ошибка запуска: " + ex.Message);
            }
        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            autoTimer.Stop();
            server.Stop();

            startButton.Enabled = true;
            stopButton.Enabled = false;
            portBox.Enabled = true;
            Log("Сервер остановлен.");
            UpdateUi();
        }

        private void Server_ClientConnected(string ip)
        {
            Post(delegate
            {
                autoSent = 0;
                Log("Клиент подключён: " + ip);
                UpdateUi();

                if (IsComputerMode)
                {
                    StartAutoTimer();
                }
            });
        }

        private void Server_MessageReceived(string line)
        {
            Post(delegate
            {
                Log("Клиент: " + line);

                if (Phrases.IsGoodbye(line))
                {
                    Log("Клиент попрощался. Соединение завершается.");
                    autoTimer.Stop();
                    server.CloseClient();
                    return;
                }

                if (IsComputerMode)
                {
                    SendComputerMessage();
                }
            });
        }

        private void Server_ClientDisconnected()
        {
            Post(delegate
            {
                autoTimer.Stop();
                autoSent = 0;
                Log("Соединение закрыто.");
                UpdateUi();
            });
        }

        private void SendButton_Click(object sender, EventArgs e)
        {
            SendMessage();
        }

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SendMessage();
            }
        }

        private void SendMessage()
        {
            string text = inputBox.Text.Trim();
            if (text.Length == 0)
            {
                return;
            }

            if (!server.IsConnected)
            {
                Log("Нет активного соединения.");
                return;
            }

            server.Send(text);
            Log("Сервер (вы): " + text);
            inputBox.Clear();

            if (Phrases.IsGoodbye(text))
            {
                autoTimer.Stop();
                server.CloseClient();
            }
        }

        private void SendComputerMessage()
        {
            if (!server.IsConnected)
            {
                return;
            }

            if (autoSent >= MaxAutoMessages)
            {
                server.Send("Bye");
                Log("Сервер (компьютер): Bye");
                autoTimer.Stop();
                server.CloseClient();
                return;
            }

            string phrase = Phrases.Next();
            autoSent++;
            server.Send(phrase);
            Log("Сервер (компьютер): " + phrase);
        }

        private void AutoTimer_Tick(object sender, EventArgs e)
        {
            if (!IsComputerMode || !server.IsConnected)
            {
                autoTimer.Stop();
                return;
            }

            SendComputerMessage();
        }

        private void ModeBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsComputerMode && server.IsConnected)
            {
                StartAutoTimer();
            }
            else
            {
                autoTimer.Stop();
            }
        }

        private void StartAutoTimer()
        {
            autoSent = 0;
            autoTimer.Start();
        }

        private void UpdateUi()
        {
            bool connected = server.IsConnected;
            inputBox.Enabled = connected;
            sendButton.Enabled = connected;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            autoTimer.Stop();
            server.Stop();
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
