using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Homework.Task2.Server
{
    public class Form1 : Form
    {
        private NumericUpDown portBox;
        private Button startButton;
        private Button stopButton;
        private TextBox logBox;

        private Socket listenSocket;

        private class StateObject
        {
            public Socket workSocket;
            public byte[] buffer = new byte[1024];
        }

        public Form1()
        {
            Text = "Задание 2. Сервер — дата и время";
            ClientSize = new Size(620, 420);
            MinimumSize = new Size(520, 360);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label portLabel = new Label();
            portLabel.Text = "Порт:";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(12, 16);

            portBox = new NumericUpDown();
            portBox.Minimum = 1;
            portBox.Maximum = 65535;
            portBox.Value = 20001;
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

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 48);
            logBox.Size = new Size(596, 360);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(portLabel);
            Controls.Add(portBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(logBox);

            FormClosing += Form1_FormClosing;
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            try
            {
                listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                listenSocket.Bind(new IPEndPoint(IPAddress.Any, (int)portBox.Value));
                listenSocket.Listen(10);
                listenSocket.BeginAccept(new AsyncCallback(MyAcceptCallback), listenSocket);

                Log("Сервер запущен на порту " + portBox.Value + ". Ожидание клиентов...");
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
            if (listenSocket != null)
            {
                try
                {
                    listenSocket.Close();
                }
                catch (Exception)
                {
                }

                listenSocket = null;
            }

            startButton.Enabled = true;
            stopButton.Enabled = false;
            portBox.Enabled = true;
            Log("Сервер остановлен.");
        }

        private void MyAcceptCallback(IAsyncResult ia)
        {
            Socket listener = (Socket)ia.AsyncState;
            Socket ns;

            try
            {
                ns = listener.EndAccept(ia);
            }
            catch (Exception)
            {
                return;
            }

            IPEndPoint clientEP = (IPEndPoint)ns.RemoteEndPoint;
            Log("Клиент подключён: " + clientEP.Address);

            try
            {
                listener.BeginAccept(new AsyncCallback(MyAcceptCallback), listener);
            }
            catch (Exception)
            {
            }

            StateObject state = new StateObject();
            state.workSocket = ns;
            ns.BeginReceive(state.buffer, 0, state.buffer.Length, SocketFlags.None,
                new AsyncCallback(MyReceiveCallback), state);
        }

        private void MyReceiveCallback(IAsyncResult ia)
        {
            StateObject state = (StateObject)ia.AsyncState;
            Socket ns = state.workSocket;

            int l;
            try
            {
                l = ns.EndReceive(ia);
            }
            catch (Exception)
            {
                return;
            }

            if (l <= 0)
            {
                ns.Close();
                return;
            }

            IPEndPoint clientEP = (IPEndPoint)ns.RemoteEndPoint;
            string request = Encoding.UTF8.GetString(state.buffer, 0, l).Trim().ToLowerInvariant();

            string answer;
            if (request == "дата")
            {
                answer = DateTime.Now.ToLongDateString();
            }
            else if (request == "время")
            {
                answer = DateTime.Now.ToLongTimeString();
            }
            else
            {
                answer = "Неизвестный запрос. Ожидалось \"дата\" или \"время\".";
            }

            Log("Запрос от " + clientEP.Address + ": " + request);
            Log("Отправлено: " + answer);

            byte[] data = Encoding.UTF8.GetBytes(answer);
            ns.BeginSend(data, 0, data.Length, SocketFlags.None,
                new AsyncCallback(MySendCallback), ns);
        }

        private void MySendCallback(IAsyncResult ia)
        {
            Socket ns = (Socket)ia.AsyncState;

            try
            {
                ns.EndSend(ia);
            }
            finally
            {
                try
                {
                    ns.Shutdown(SocketShutdown.Both);
                }
                catch (Exception)
                {
                }

                ns.Close();
                Log("Соединение закрыто.");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (listenSocket != null)
            {
                try
                {
                    listenSocket.Close();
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
    }
}
