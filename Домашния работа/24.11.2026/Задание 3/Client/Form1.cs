using System;
using System.Drawing;
using System.Windows.Forms;

namespace Homework.Task3.Client
{
    public class Form1 : Form
    {
        private const int MaxAutoMessages = 8;

        private TextBox hostBox;
        private NumericUpDown portBox;
        private Button connectButton;
        private Button disconnectButton;
        private ComboBox modeBox;
        private TextBox logBox;
        private TextBox inputBox;
        private Button sendButton;

        private ChatClient client = new ChatClient();
        private Timer autoTimer = new Timer();
        private int autoSent;

        private bool IsComputerMode
        {
            get { return modeBox.SelectedIndex == 1; }
        }

        public Form1()
        {
            Text = "Задание 3. Клиент — чат";
            ClientSize = new Size(760, 520);
            MinimumSize = new Size(660, 460);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label hostLabel = new Label();
            hostLabel.Text = "IP-адрес:";
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(12, 16);

            hostBox = new TextBox();
            hostBox.Text = "127.0.0.1";
            hostBox.Location = new Point(80, 13);
            hostBox.Width = 120;

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(210, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 20002;
            portBox.Location = new Point(252, 13);
            portBox.Width = 70;

            connectButton = new Button();
            connectButton.Text = "Подсоединиться";
            connectButton.Location = new Point(332, 11);
            connectButton.Size = new Size(120, 27);
            connectButton.Click += ConnectButton_Click;

            disconnectButton = new Button();
            disconnectButton.Text = "Отключиться";
            disconnectButton.Location = new Point(460, 11);
            disconnectButton.Size = new Size(110, 27);
            disconnectButton.Enabled = false;
            disconnectButton.Click += DisconnectButton_Click;

            Label modeLabel = new Label();
            modeLabel.Text = "Режим клиента:";
            modeLabel.AutoSize = true;
            modeLabel.Location = new Point(586, 16);

            modeBox = new ComboBox();
            modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            modeBox.Location = new Point(700, 13);
            modeBox.Width = 48;
            modeBox.Items.Add("Человек");
            modeBox.Items.Add("Компьютер");
            modeBox.SelectedIndex = 0;
            modeBox.SelectedIndexChanged += ModeBox_SelectedIndexChanged;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 48);
            logBox.Size = new Size(736, 380);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            inputBox = new TextBox();
            inputBox.Location = new Point(12, 440);
            inputBox.Size = new Size(606, 27);
            inputBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            inputBox.Enabled = false;
            inputBox.KeyDown += InputBox_KeyDown;

            sendButton = new Button();
            sendButton.Text = "Отправить";
            sendButton.Location = new Point(628, 438);
            sendButton.Size = new Size(120, 27);
            sendButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            sendButton.Enabled = false;
            sendButton.Click += SendButton_Click;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(connectButton);
            Controls.Add(disconnectButton);
            Controls.Add(modeLabel);
            Controls.Add(modeBox);
            Controls.Add(logBox);
            Controls.Add(inputBox);
            Controls.Add(sendButton);

            autoTimer.Interval = 2500;
            autoTimer.Tick += AutoTimer_Tick;

            client.Connected += Client_Connected;
            client.MessageReceived += Client_MessageReceived;
            client.Disconnected += Client_Disconnected;

            FormClosing += Form1_FormClosing;
        }

        private void ConnectButton_Click(object sender, EventArgs e)
        {
            try
            {
                Log("Подключение к " + hostBox.Text.Trim() + ":" + portBox.Value + "...");
                connectButton.Enabled = false;
                client.Connect(hostBox.Text.Trim(), (int)portBox.Value);
            }
            catch (Exception ex)
            {
                Log("Ошибка: " + ex.Message);
                connectButton.Enabled = true;
            }
        }

        private void DisconnectButton_Click(object sender, EventArgs e)
        {
            client.Close();
        }

        private void Client_Connected(string ip)
        {
            Post(delegate
            {
                autoSent = 0;
                Log("Соединение установлено с " + ip);
                disconnectButton.Enabled = true;
                UpdateUi();

                if (IsComputerMode)
                {
                    StartAutoTimer();
                }
            });
        }

        private void Client_MessageReceived(string line)
        {
            Post(delegate
            {
                Log("Сервер: " + line);

                if (Phrases.IsGoodbye(line))
                {
                    Log("Сервер попрощался. Соединение завершается.");
                    autoTimer.Stop();
                    client.Close();
                    return;
                }

                if (IsComputerMode)
                {
                    SendComputerMessage();
                }
            });
        }

        private void Client_Disconnected()
        {
            Post(delegate
            {
                autoTimer.Stop();
                autoSent = 0;
                Log("Соединение закрыто.");
                connectButton.Enabled = true;
                disconnectButton.Enabled = false;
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

            if (!client.IsConnected)
            {
                Log("Нет активного соединения.");
                return;
            }

            client.Send(text);
            Log("Клиент (вы): " + text);
            inputBox.Clear();

            if (Phrases.IsGoodbye(text))
            {
                autoTimer.Stop();
                client.Close();
            }
        }

        private void SendComputerMessage()
        {
            if (!client.IsConnected)
            {
                return;
            }

            if (autoSent >= MaxAutoMessages)
            {
                client.Send("Bye");
                Log("Клиент (компьютер): Bye");
                autoTimer.Stop();
                client.Close();
                return;
            }

            string phrase = Phrases.Next();
            autoSent++;
            client.Send(phrase);
            Log("Клиент (компьютер): " + phrase);
        }

        private void AutoTimer_Tick(object sender, EventArgs e)
        {
            if (!IsComputerMode || !client.IsConnected)
            {
                autoTimer.Stop();
                return;
            }

            SendComputerMessage();
        }

        private void ModeBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsComputerMode && client.IsConnected)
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
            bool connected = client.IsConnected;
            inputBox.Enabled = connected;
            sendButton.Enabled = connected;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            autoTimer.Stop();
            client.Close();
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
