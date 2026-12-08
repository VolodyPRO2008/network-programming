using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Homework.Task2.Client
{
    public class Form1 : Form
    {
        private TextBox hostBox;
        private NumericUpDown portBox;
        private RadioButton dateRadio;
        private RadioButton timeRadio;
        private Button requestButton;
        private TextBox logBox;

        private Socket socket;
        private string requestText;

        private class StateObject
        {
            public Socket workSocket;
            public byte[] buffer = new byte[1024];
        }

        public Form1()
        {
            Text = "Задание 2. Клиент — дата и время";
            ClientSize = new Size(620, 420);
            MinimumSize = new Size(520, 360);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label hostLabel = new Label();
            hostLabel.Text = "IP-адрес:";
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(12, 16);

            hostBox = new TextBox();
            hostBox.Text = "127.0.0.1";
            hostBox.Location = new Point(80, 13);
            hostBox.Width = 130;

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(224, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 20001;
            portBox.Location = new Point(266, 13);
            portBox.Width = 80;

            dateRadio = new RadioButton();
            dateRadio.Text = "Дата";
            dateRadio.AutoSize = true;
            dateRadio.Checked = true;
            dateRadio.Location = new Point(370, 13);

            timeRadio = new RadioButton();
            timeRadio.Text = "Время";
            timeRadio.AutoSize = true;
            timeRadio.Location = new Point(440, 13);

            requestButton = new Button();
            requestButton.Text = "Запросить";
            requestButton.Location = new Point(520, 11);
            requestButton.Size = new Size(100, 27);
            requestButton.Click += RequestButton_Click;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 48);
            logBox.Size = new Size(596, 360);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(dateRadio);
            Controls.Add(timeRadio);
            Controls.Add(requestButton);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void RequestButton_Click(object sender, EventArgs e)
        {
            requestText = dateRadio.Checked ? "дата" : "время";

            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint ep = new IPEndPoint(IPAddress.Parse(hostBox.Text.Trim()), (int)portBox.Value);

                Log("Подключение к " + ep.Address + ":" + ep.Port + "...");
                requestButton.Enabled = false;
                dateRadio.Enabled = false;
                timeRadio.Enabled = false;
                socket.BeginConnect(ep, new AsyncCallback(MyConnectCallback), socket);
            }
            catch (Exception ex)
            {
                Log("Ошибка: " + ex.Message);
                ResetUi();
            }
        }

        private void MyConnectCallback(IAsyncResult ia)
        {
            Socket s = (Socket)ia.AsyncState;

            try
            {
                s.EndConnect(ia);
            }
            catch (Exception ex)
            {
                Post(delegate
                {
                    Log("Не удалось подключиться: " + ex.Message);
                    ResetUi();
                });
                return;
            }

            Log("Соединение установлено. Отправлен запрос: " + requestText);
            byte[] data = Encoding.UTF8.GetBytes(requestText);
            s.BeginSend(data, 0, data.Length, SocketFlags.None,
                new AsyncCallback(MySendCallback), s);
        }

        private void MySendCallback(IAsyncResult ia)
        {
            Socket s = (Socket)ia.AsyncState;
            s.EndSend(ia);

            StateObject state = new StateObject();
            state.workSocket = s;
            s.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                new AsyncCallback(MyReceiveCallback), state);
        }

        private void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket s = state.workSocket;

            int l;
            try
            {
                l = s.EndReceive(ia);
            }
            catch (Exception)
            {
                Post(ResetUi);
                return;
            }

            if (l <= 0)
            {
                Post(delegate
                {
                    Log("Сервер закрыл соединение.");
                    ResetUi();
                });
                return;
            }

            string answer = Encoding.UTF8.GetString(state.buffer, 0, l);
            Log("Ответ сервера: " + answer);

            s.Shutdown(SocketShutdown.Both);
            s.Close();

            Post(delegate
            {
                Log("Соединение закрыто.");
                ResetUi();
            });
        }

        private void ResetUi()
        {
            requestButton.Enabled = true;
            dateRadio.Enabled = true;
            timeRadio.Enabled = true;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (socket != null)
            {
                try
                {
                    socket.Close();
                }
                catch (Exception)
                {
                }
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
