using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Homework.Task1.Client
{
    public class Form1 : Form
    {
        private TextBox hostBox;
        private NumericUpDown portBox;
        private Button connectButton;
        private TextBox logBox;

        private Socket socket;

        private class StateObject
        {
            public Socket workSocket;
            public byte[] buffer = new byte[1024];
        }

        public Form1()
        {
            Text = "Задание 1. Клиент";
            ClientSize = new Size(600, 400);
            MinimumSize = new Size(500, 350);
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
            portBox.Value = 20000;
            portBox.Location = new Point(266, 13);
            portBox.Width = 80;

            connectButton = new Button();
            connectButton.Text = "Подсоединиться";
            connectButton.Location = new Point(360, 11);
            connectButton.Size = new Size(130, 27);
            connectButton.Click += ConnectButton_Click;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 48);
            logBox.Size = new Size(576, 340);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(hostLabel);
            Controls.Add(hostBox);
            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(connectButton);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void ConnectButton_Click(object sender, EventArgs e)
        {
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPEndPoint ep = new IPEndPoint(IPAddress.Parse(hostBox.Text.Trim()), (int)portBox.Value);

                Log("Подключение к " + ep.Address + ":" + ep.Port + "...");
                connectButton.Enabled = false;
                socket.BeginConnect(ep, new AsyncCallback(MyConnectCallback), socket);
            }
            catch (Exception ex)
            {
                Log("Ошибка: " + ex.Message);
                connectButton.Enabled = true;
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
                    connectButton.Enabled = true;
                });
                return;
            }

            IPEndPoint ep = (IPEndPoint)s.RemoteEndPoint;
            Log("Соединение установлено с " + ep.Address + ":" + ep.Port);

            byte[] greeting = Encoding.UTF8.GetBytes("Привет, сервер!");
            Log("Отправлено серверу: Привет, сервер!");
            s.BeginSend(greeting, 0, greeting.Length, SocketFlags.None,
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
                Post(delegate { connectButton.Enabled = true; });
                return;
            }

            if (l <= 0)
            {
                Post(delegate
                {
                    Log("Сервер закрыл соединение.");
                    connectButton.Enabled = true;
                });
                return;
            }

            IPEndPoint ep = (IPEndPoint)s.RemoteEndPoint;
            string answer = Encoding.UTF8.GetString(state.buffer, 0, l);
            Log("В " + DateTime.Now.ToString("HH:mm") + " от " + ep.Address + " получена строка: " + answer);

            s.Shutdown(SocketShutdown.Both);
            s.Close();

            Post(delegate
            {
                Log("Соединение закрыто.");
                connectButton.Enabled = true;
            });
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
