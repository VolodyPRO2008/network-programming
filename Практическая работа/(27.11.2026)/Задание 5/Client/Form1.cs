using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Practical.Price;

namespace Practical.Task5.Client
{
    // Оконный клиент (задание 5): подключение к UDP-серверу,
    // список деталей и запрос цены. Сетевой слой — в PriceClient.
    public class Form1 : Form
    {
        TextBox hostBox;
        NumericUpDown portBox;
        TextBox idBox;

        Button connectButton;
        Button disconnectButton;
        Button priceButton;
        Button refreshButton;

        ListBox partsList;
        Label statusLabel;
        Label priceLabel;
        TextBox logBox;

        PriceClient client;

        class PartItem
        {
            public readonly PartInfo Part;

            public PartItem(PartInfo part)
            {
                Part = part;
            }

            public override string ToString()
            {
                return Part.Name + " — " + Money.Format(Part.Price);
            }
        }

        public Form1()
        {
            Text = "Задание 5. Клиент: цены на комплектующие (сервер ведёт журнал)";
            ClientSize = new Size(720, 560);
            MinimumSize = new Size(680, 520);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            ClientSettings defaults = ClientSettings.Load(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "client.txt"));

            BuildInterface();
            hostBox.Text = defaults.Host;
            portBox.Value = Math.Min(portBox.Maximum, Math.Max(portBox.Minimum, defaults.Port));
            idBox.Text = defaults.ClientId;
            UpdateButtons();
        }

        void BuildInterface()
        {
            Label hostLabel = new Label();
            hostLabel.Text = "Сервер:";
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(12, 18);

            hostBox = new TextBox();
            hostBox.Location = new Point(72, 15);
            hostBox.Width = 200;

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(292, 18);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Location = new Point(338, 15);
            portBox.Width = 80;

            Label idLabel = new Label();
            idLabel.Text = "Имя клиента:";
            idLabel.AutoSize = true;
            idLabel.Location = new Point(436, 18);

            idBox = new TextBox();
            idBox.Location = new Point(532, 15);
            idBox.Width = 176;

            connectButton = new Button();
            connectButton.Text = "Подключиться";
            connectButton.Location = new Point(12, 50);
            connectButton.Size = new Size(130, 30);
            connectButton.Click += ConnectButton_Click;

            disconnectButton = new Button();
            disconnectButton.Text = "Отключиться";
            disconnectButton.Location = new Point(152, 50);
            disconnectButton.Size = new Size(130, 30);
            disconnectButton.Click += DisconnectButton_Click;

            refreshButton = new Button();
            refreshButton.Text = "Обновить список";
            refreshButton.Location = new Point(292, 50);
            refreshButton.Size = new Size(140, 30);
            refreshButton.Click += RefreshButton_Click;

            statusLabel = new Label();
            statusLabel.Text = "Подключение не выполнено.";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 92);

            partsList = new ListBox();
            partsList.Location = new Point(12, 118);
            partsList.Size = new Size(330, 210);
            partsList.IntegralHeight = false;

            priceLabel = new Label();
            priceLabel.Text = "Выберите деталь и нажмите «Узнать цену».";
            priceLabel.Location = new Point(360, 118);
            priceLabel.Size = new Size(348, 60);
            priceLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            priceLabel.TextAlign = ContentAlignment.MiddleLeft;

            priceButton = new Button();
            priceButton.Text = "Узнать цену выбранной детали";
            priceButton.Location = new Point(360, 190);
            priceButton.Size = new Size(250, 36);
            priceButton.Click += PriceButton_Click;

            Label hintLabel = new Label();
            hintLabel.Text = "Список деталей приходит с сервера. Один сервер обслуживает много клиентов.";
            hintLabel.AutoSize = true;
            hintLabel.Location = new Point(360, 240);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 300);
            logBox.Size = new Size(696, 248);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(idLabel);
            Controls.Add(idBox);
            Controls.Add(connectButton);
            Controls.Add(disconnectButton);
            Controls.Add(refreshButton);
            Controls.Add(statusLabel);
            Controls.Add(partsList);
            Controls.Add(priceLabel);
            Controls.Add(priceButton);
            Controls.Add(hintLabel);
            Controls.Add(logBox);
        }

        void ConnectButton_Click(object sender, EventArgs e)
        {
            if (client != null && client.IsConnected)
            {
                return;
            }

            string id = idBox.Text.Trim();

            if (id.Length == 0)
            {
                Append("Введите имя клиента.");
                return;
            }

            ClientSettings settings = new ClientSettings();
            settings.Host = hostBox.Text.Trim();
            settings.Port = (int)portBox.Value;
            settings.ClientId = id;

            PriceClient newClient = new PriceClient(settings);
            newClient.Message += Client_Message;
            newClient.Kicked += Client_Kicked;
            client = newClient;

            SetBusy(true);

            Thread thread = new Thread(delegate()
            {
                Reply reply = newClient.Connect();

                Post(delegate
                {
                    if (reply.Ok)
                    {
                        statusLabel.Text = "Подключено: " + settings.ClientId + ".";
                        Append("Подключение к " + settings.Host + ":" + settings.Port + " выполнено.");
                        LoadParts();
                    }
                    else
                    {
                        statusLabel.Text = "Не подключено.";
                        Append("Не удалось подключиться: " + reply.ErrorText() + ".");
                        SetBusy(false);
                        UpdateButtons();
                    }
                });
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void DisconnectButton_Click(object sender, EventArgs e)
        {
            if (client == null)
            {
                return;
            }

            SetBusy(true);

            Thread thread = new Thread(delegate()
            {
                client.Disconnect();

                Post(delegate
                {
                    statusLabel.Text = "Отключено.";
                    priceLabel.Text = "Выберите деталь и нажмите «Узнать цену».";
                    partsList.Items.Clear();
                    Append("Клиент отключён.");
                    SetBusy(false);
                    UpdateButtons();
                });
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void RefreshButton_Click(object sender, EventArgs e)
        {
            if (client == null || !client.IsConnected)
            {
                Append("Сначала подключитесь к серверу.");
                return;
            }

            LoadParts();
        }

        void LoadParts()
        {
            if (client == null || !client.IsConnected)
            {
                return;
            }

            SetBusy(true);

            Thread thread = new Thread(delegate()
            {
                Reply reply = client.ListParts();

                Post(delegate
                {
                    partsList.Items.Clear();

                    if (reply.Ok)
                    {
                        foreach (PartInfo part in reply.Items)
                        {
                            partsList.Items.Add(new PartItem(part));
                        }

                        statusLabel.Text = "Подключено: " + client.ClientId + ". Деталей: " + reply.Items.Count + ".";
                        Append("Получен список деталей (" + reply.Items.Count + ").");

                        if (partsList.Items.Count > 0)
                        {
                            partsList.SelectedIndex = 0;
                        }
                    }
                    else
                    {
                        statusLabel.Text = "Ошибка получения списка.";
                        Append("Список не получен: " + reply.ErrorText() + ".");
                    }

                    SetBusy(false);
                    UpdateButtons();
                });
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void PriceButton_Click(object sender, EventArgs e)
        {
            if (client == null || !client.IsConnected)
            {
                Append("Сначала подключитесь к серверу.");
                return;
            }

            PartItem item = partsList.SelectedItem as PartItem;

            if (item == null)
            {
                Append("Выберите деталь в списке.");
                return;
            }

            SetBusy(true);

            Thread thread = new Thread(delegate()
            {
                Reply reply = client.GetPrice(item.Part.Name);

                Post(delegate
                {
                    if (reply.Kicked)
                    {
                        priceLabel.Text = "Сервер отключил клиента";
                        Append("Сервер отключил клиента: " + reply.Detail + ".");
                    }
                    else if (reply.Ok)
                    {
                        decimal price = Money.Parse(reply.Value);
                        priceLabel.Text = item.Part.Name + ": " + Money.Format(price);
                        Append("Запрос «" + item.Part.Name + "»: " + Money.Format(price) + ".");
                    }
                    else
                    {
                        priceLabel.Text = "Отказ: " + reply.ErrorText();
                        Append("Отказ по запросу «" + item.Part.Name + "»: " + reply.ErrorText() + ".");
                    }

                    SetBusy(false);
                    UpdateButtons();
                });
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void Client_Message(string text)
        {
            Post(delegate { Append(text); });
        }

        void Client_Kicked()
        {
            Post(delegate
            {
                statusLabel.Text = "Сервер отключил клиента.";
                Append("Соединение закрыто сервером.");
                SetBusy(false);
                UpdateButtons();
            });
        }

        void UpdateButtons()
        {
            bool connected = client != null && client.IsConnected;

            connectButton.Enabled = !connected;
            disconnectButton.Enabled = connected;
            priceButton.Enabled = connected;
            refreshButton.Enabled = connected;

            hostBox.Enabled = !connected;
            portBox.Enabled = !connected;
            idBox.Enabled = !connected;
        }

        void SetBusy(bool busy)
        {
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;

            if (busy)
            {
                connectButton.Enabled = false;
                disconnectButton.Enabled = false;
                priceButton.Enabled = false;
                refreshButton.Enabled = false;
            }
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
            if (client != null)
            {
                client.Disconnect();
                client = null;
            }

            base.OnFormClosing(e);
        }
    }
}
