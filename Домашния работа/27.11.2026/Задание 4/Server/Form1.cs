using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Currency.Task4.Server
{
    public class Form1 : Form
    {
        private NumericUpDown portBox;
        private Button startButton;
        private Button stopButton;
        private Label statusLabel;

        private GroupBox usersBox;
        private TextBox loginBox;
        private TextBox passBox;
        private Button addUserButton;
        private Button removeUserButton;
        private ListBox usersList;
        private TextBox logBox;

        // Логин -> пароль. Список настраивается в окне сервера.
        private Dictionary<string, string> users = new Dictionary<string, string>();
        private CurrencyServer server;

        public Form1()
        {
            Text = "Задание 4. Сервер — вход по логину и паролю";
            ClientSize = new Size(900, 600);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(12, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 21103;
            portBox.Location = new Point(58, 13);
            portBox.Width = 80;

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

            usersBox = new GroupBox();
            usersBox.Text = "Пользователи";
            usersBox.Location = new Point(12, 84);
            usersBox.Size = new Size(270, 504);
            usersBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

            Label loginLabel = new Label();
            loginLabel.Text = "Логин:";
            loginLabel.AutoSize = true;
            loginLabel.Location = new Point(12, 28);

            loginBox = new TextBox();
            loginBox.Location = new Point(75, 25);
            loginBox.Width = 180;

            Label passLabel = new Label();
            passLabel.Text = "Пароль:";
            passLabel.AutoSize = true;
            passLabel.Location = new Point(12, 58);

            passBox = new TextBox();
            passBox.Location = new Point(75, 55);
            passBox.Width = 180;
            passBox.UseSystemPasswordChar = true;

            addUserButton = new Button();
            addUserButton.Text = "Добавить";
            addUserButton.Location = new Point(12, 90);
            addUserButton.Size = new Size(115, 27);
            addUserButton.Click += AddUserButton_Click;

            removeUserButton = new Button();
            removeUserButton.Text = "Удалить";
            removeUserButton.Location = new Point(140, 90);
            removeUserButton.Size = new Size(115, 27);
            removeUserButton.Click += RemoveUserButton_Click;

            usersList = new ListBox();
            usersList.Location = new Point(12, 128);
            usersList.Size = new Size(243, 360);
            usersList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

            usersBox.Controls.Add(loginLabel);
            usersBox.Controls.Add(loginBox);
            usersBox.Controls.Add(passLabel);
            usersBox.Controls.Add(passBox);
            usersBox.Controls.Add(addUserButton);
            usersBox.Controls.Add(removeUserButton);
            usersBox.Controls.Add(usersList);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(292, 84);
            logBox.Size = new Size(596, 504);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(statusLabel);
            Controls.Add(usersBox);
            Controls.Add(logBox);

            users["student"] = "12345";
            RefreshUsers();

            FormClosing += Form1_FormClosing;
        }

        private void AddUserButton_Click(object sender, EventArgs e)
        {
            string login = loginBox.Text.Trim();
            string password = passBox.Text;

            if (login.Length == 0 || password.Length == 0)
            {
                Log("Введите логин и пароль.");
                return;
            }

            if (login.IndexOf(' ') >= 0)
            {
                Log("Логин не должен содержать пробелов.");
                return;
            }

            users[login] = password;
            loginBox.Clear();
            passBox.Clear();
            RefreshUsers();
            Log("Добавлен пользователь: " + login);
        }

        private void RemoveUserButton_Click(object sender, EventArgs e)
        {
            if (usersList.SelectedItem == null)
            {
                Log("Выберите пользователя в списке.");
                return;
            }

            string login = (string)usersList.SelectedItem;
            users.Remove(login);
            RefreshUsers();
            Log("Удалён пользователь: " + login);
        }

        private void RefreshUsers()
        {
            usersList.Items.Clear();

            foreach (string login in users.Keys)
            {
                usersList.Items.Add(login);
            }

            removeUserButton.Enabled = users.Count > 0;
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            if (users.Count == 0)
            {
                Log("Добавьте хотя бы одного пользователя.");
                return;
            }

            CurrencyServerOptions options = new CurrencyServerOptions();
            options.Port = (int)portBox.Value;
            options.RequireAuth = true;
            options.Users = new Dictionary<string, string>(users);

            server = new CurrencyServer();
            server.Log += Server_Log;
            server.ClientConnected += Server_ClientConnected;
            server.ClientDisconnected += Server_ClientDisconnected;

            try
            {
                server.Start(options);

                startButton.Enabled = false;
                stopButton.Enabled = true;
                portBox.Enabled = false;
                usersBox.Enabled = false;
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
            usersBox.Enabled = true;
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
