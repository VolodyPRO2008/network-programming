using System;
using System.Drawing;
using System.Windows.Forms;

namespace Currency.Task4.Client
{
    public class Form1 : Form
    {
        private TextBox hostBox;
        private NumericUpDown portBox;
        private TextBox loginBox;
        private TextBox passBox;
        private ComboBox fromBox;
        private ComboBox toBox;
        private Button connectButton;
        private Button disconnectButton;
        private Button rateButton;
        private Label statusLabel;
        private TextBox logBox;

        private CurrencyClient client;

        public Form1()
        {
            Text = "Задание 4. Клиент — вход по логину и паролю";
            ClientSize = new Size(900, 600);
            MinimumSize = new Size(820, 560);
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
            portBox.Value = 21103;
            portBox.Location = new Point(252, 13);
            portBox.Width = 70;

            Label loginLabel = new Label();
            loginLabel.Text = "Логин:";
            loginLabel.AutoSize = true;
            loginLabel.Location = new Point(340, 16);

            loginBox = new TextBox();
            loginBox.Text = "student";
            loginBox.Location = new Point(400, 13);
            loginBox.Width = 100;

            Label passLabel = new Label();
            passLabel.Text = "Пароль:";
            passLabel.AutoSize = true;
            passLabel.Location = new Point(510, 16);

            passBox = new TextBox();
            passBox.Text = "12345";
            passBox.UseSystemPasswordChar = true;
            passBox.Location = new Point(568, 13);
            passBox.Width = 100;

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

            Label fromLabel = new Label();
            fromLabel.Text = "Из валюты:";
            fromLabel.AutoSize = true;
            fromLabel.Location = new Point(330, 52);

            fromBox = new ComboBox();
            fromBox.DropDownStyle = ComboBoxStyle.DropDownList;
            fromBox.Location = new Point(415, 49);
            fromBox.Width = 90;

            Label toLabel = new Label();
            toLabel.Text = "в валюту:";
            toLabel.AutoSize = true;
            toLabel.Location = new Point(515, 52);

            toBox = new ComboBox();
            toBox.DropDownStyle = ComboBoxStyle.DropDownList;
            toBox.Location = new Point(590, 49);
            toBox.Width = 90;

            rateButton = new Button();
            rateButton.Text = "Получить курс";
            rateButton.Location = new Point(700, 48);
            rateButton.Size = new Size(150, 27);
            rateButton.Enabled = false;
            rateButton.Click += RateButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Нет соединения";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 96);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 126);
            logBox.Size = new Size(876, 462);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(loginLabel);
            Controls.Add(loginBox);
            Controls.Add(passLabel);
            Controls.Add(passBox);
            Controls.Add(connectButton);
            Controls.Add(disconnectButton);
            Controls.Add(fromLabel);
            Controls.Add(fromBox);
            Controls.Add(toLabel);
            Controls.Add(toBox);
            Controls.Add(rateButton);
            Controls.Add(statusLabel);
            Controls.Add(logBox);

            foreach (string code in Rates.Codes)
            {
                fromBox.Items.Add(code);
                toBox.Items.Add(code);
            }

            fromBox.SelectedIndex = 0;
            toBox.SelectedIndex = 1;

            FormClosing += Form1_FormClosing;
        }

        private void ConnectButton_Click(object sender, EventArgs e)
        {
            string login = loginBox.Text.Trim();
            string password = passBox.Text;

            if (login.Length == 0 || password.Length == 0)
            {
                Log("Введите логин и пароль.");
                return;
            }

            try
            {
                client = new CurrencyClient();
                client.Connected += Client_Connected;
                client.RateReceived += Client_RateReceived;
                client.ServerMessage += Client_ServerMessage;
                client.Disconnected += Client_Disconnected;

                string host = hostBox.Text.Trim();
                int port = (int)portBox.Value;

                Log("Подключение к " + host + ":" + port + " как " + login + "...");

                connectButton.Enabled = false;
                hostBox.Enabled = false;
                portBox.Enabled = false;
                loginBox.Enabled = false;
                passBox.Enabled = false;

                client.Connect(host, port, login, password);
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

        private void RateButton_Click(object sender, EventArgs e)
        {
            if (client != null && fromBox.SelectedItem != null && toBox.SelectedItem != null)
            {
                client.RequestRate((string)fromBox.SelectedItem, (string)toBox.SelectedItem);
            }
        }

        private void Client_Connected()
        {
            Post(delegate
            {
                Log("Сервер принял подключение.");
                statusLabel.Text = "Соединение установлено";
                disconnectButton.Enabled = true;
                rateButton.Enabled = true;
            });
        }

        private void Client_RateReceived(string text)
        {
            Post(delegate
            {
                Log("Курс: " + text);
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
            loginBox.Enabled = true;
            passBox.Enabled = true;
            disconnectButton.Enabled = false;
            rateButton.Enabled = false;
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
