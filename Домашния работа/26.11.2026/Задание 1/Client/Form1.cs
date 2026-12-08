using System;
using System.Drawing;
using System.Windows.Forms;

namespace Module3.Task1.Client
{
    public class Form1 : Form
    {
        private TextBox hostBox;
        private NumericUpDown portBox;
        private Button connectButton;
        private Button disconnectButton;
        private Button quoteButton;
        private Label statusLabel;
        private TextBox logBox;

        private QuoteClient client;

        public Form1()
        {
            Text = "Задание 1. Клиент — генератор цитат";
            ClientSize = new Size(780, 540);
            MinimumSize = new Size(700, 480);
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
            portBox.Value = 21000;
            portBox.Location = new Point(252, 13);
            portBox.Width = 70;


            connectButton = new Button();
            connectButton.Text = "Подсоединиться";
            connectButton.Location = new Point(12, 48);
            connectButton.Size = new Size(130, 27);
            connectButton.Click += ConnectButton_Click;

            disconnectButton = new Button();
            disconnectButton.Text = "Отсоединиться";
            disconnectButton.Location = new Point(150, 48);
            disconnectButton.Size = new Size(130, 27);
            disconnectButton.Enabled = false;
            disconnectButton.Click += DisconnectButton_Click;

            quoteButton = new Button();
            quoteButton.Text = "Получить цитату";
            quoteButton.Location = new Point(288, 48);
            quoteButton.Size = new Size(150, 27);
            quoteButton.Enabled = false;
            quoteButton.Click += QuoteButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Нет соединения";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(450, 54);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 84);
            logBox.Size = new Size(756, 444);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(connectButton);
            Controls.Add(disconnectButton);
            Controls.Add(quoteButton);
            Controls.Add(statusLabel);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void ConnectButton_Click(object sender, EventArgs e)
        {
            try
            {
                client = new QuoteClient();
                client.Connected += Client_Connected;
                client.QuoteReceived += Client_QuoteReceived;
                client.ServerMessage += Client_ServerMessage;
                client.Disconnected += Client_Disconnected;

                string host = hostBox.Text.Trim();
                int port = (int)portBox.Value;

                Log("Подключение к " + host + ":" + port + "...");

                connectButton.Enabled = false;
                hostBox.Enabled = false;
                portBox.Enabled = false;

                client.Connect(host, port, "гость", "");
            }
            catch (Exception ex)
            {
                Log("Не удалось подключиться: " + ex.Message);
                ResetUi();
            }
        }

        private void DisconnectButton_Click(object sender, EventArgs e)
        {
            if (client != null)
            {
                client.Disconnect();
            }
        }

        private void QuoteButton_Click(object sender, EventArgs e)
        {
            if (client != null)
            {
                client.RequestQuote();
            }
        }

        private void Client_Connected()
        {
            Post(delegate
            {
                Log("Сервер принял подключение.");
                statusLabel.Text = "Соединение установлено";
                disconnectButton.Enabled = true;
                quoteButton.Enabled = true;
            });
        }

        private void Client_QuoteReceived(string quote)
        {
            Post(delegate
            {
                Log("Цитата: " + quote);
            });
        }

        private void Client_ServerMessage(string text)
        {
            Post(delegate
            {
                Log("Сервер: " + text);
            });
        }

        private void Client_Disconnected(string reason)
        {
            Post(delegate
            {
                Log("Соединение закрыто (" + reason + ").");
                ResetUi();
            });
        }

        private void ResetUi()
        {
            connectButton.Enabled = true;
            hostBox.Enabled = true;
            portBox.Enabled = true;

            disconnectButton.Enabled = false;
            quoteButton.Enabled = false;
            statusLabel.Text = "Нет соединения";
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (client != null)
            {
                client.Disconnect();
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
