using System;
using System.Drawing;
using System.Windows.Forms;

namespace Module5.Dice
{
    public class Form1 : Form
    {
        private RadioButton humanHumanRadio;
        private RadioButton humanComputerRadio;
        private Button rollButton;
        private Button newGameButton;
        private Label scoreLabel;
        private Label statusLabel;
        private TextBox logBox;

        private RandomOrgClient client;
        private DiceGame game;
        private bool busy;
        private Timer computerTimer;

        public Form1()
        {
            Text = "Задание 1. Игра в кости (random.org)";
            ClientSize = new Size(700, 520);
            MinimumSize = new Size(620, 460);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            GroupBox modeGroup = new GroupBox();
            modeGroup.Text = "Режим игры";
            modeGroup.Location = new Point(12, 10);
            modeGroup.Size = new Size(320, 72);

            humanHumanRadio = new RadioButton();
            humanHumanRadio.Text = "Человек — человек";
            humanHumanRadio.Location = new Point(12, 20);
            humanHumanRadio.AutoSize = true;
            humanHumanRadio.CheckedChanged += ModeRadio_CheckedChanged;

            humanComputerRadio = new RadioButton();
            humanComputerRadio.Text = "Человек — компьютер";
            humanComputerRadio.Location = new Point(12, 44);
            humanComputerRadio.AutoSize = true;
            humanComputerRadio.Checked = true;
            humanComputerRadio.CheckedChanged += ModeRadio_CheckedChanged;

            modeGroup.Controls.Add(humanHumanRadio);
            modeGroup.Controls.Add(humanComputerRadio);

            scoreLabel = new Label();
            scoreLabel.Text = "Счёт: 0 : 0";
            scoreLabel.AutoSize = true;
            scoreLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            scoreLabel.Location = new Point(360, 26);

            statusLabel = new Label();
            statusLabel.Text = "Нажмите «Бросить кости».";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 92);

            rollButton = new Button();
            rollButton.Text = "Бросить кости";
            rollButton.Location = new Point(12, 122);
            rollButton.Size = new Size(150, 32);
            rollButton.Click += RollButton_Click;

            newGameButton = new Button();
            newGameButton.Text = "Новая игра";
            newGameButton.Location = new Point(175, 122);
            newGameButton.Size = new Size(150, 32);
            newGameButton.Click += NewGameButton_Click;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 166);
            logBox.Size = new Size(676, 342);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(modeGroup);
            Controls.Add(scoreLabel);
            Controls.Add(statusLabel);
            Controls.Add(rollButton);
            Controls.Add(newGameButton);
            Controls.Add(logBox);

            AcceptButton = rollButton;

            game = new DiceGame();
            game.Mode = GameMode.HumanVsComputer;

            client = RandomOrgClient.FromConfig();
            client.RollCompleted += Client_RollCompleted;
            client.RollFailed += Client_RollFailed;

            computerTimer = new Timer();
            computerTimer.Interval = 800;
            computerTimer.Tick += ComputerTimer_Tick;

            UpdateScore();
            Log("Значения костей генерирует random.org.");
            Log("Игрок 1 — вы, игрок 2 — компьютер (или второй человек).");
        }

        private void ModeRadio_CheckedChanged(object sender, EventArgs e)
        {
            if (game == null)
            {
                return;
            }

            // Событие приходит и от снимаемой кнопки — реагируем только на выбранную.
            RadioButton radio = sender as RadioButton;

            if (radio != null && !radio.Checked)
            {
                return;
            }

            game.Mode = humanHumanRadio.Checked ? GameMode.HumanVsHuman : GameMode.HumanVsComputer;
            game.Reset();
            UpdateScore();
            statusLabel.Text = "Нажмите «Бросить кости».";
            Log("Режим: " + (game.Mode == GameMode.HumanVsHuman ? "человек — человек" : "человек — компьютер") + ". Счёт сброшен.");
        }

        private void RollButton_Click(object sender, EventArgs e)
        {
            if (busy)
            {
                return;
            }

            if (game.Turn == 2 && game.Mode == GameMode.HumanVsComputer)
            {
                return;
            }

            StartRoll();
        }

        private void StartRoll()
        {
            busy = true;
            rollButton.Enabled = false;
            newGameButton.Enabled = false;
            statusLabel.Text = "Ход игрока " + game.Turn + ": бросаю кости на random.org...";

            client.RollAsync(2);
        }

        private void NewGameButton_Click(object sender, EventArgs e)
        {
            computerTimer.Stop();
            game.Reset();
            UpdateScore();
            statusLabel.Text = "Новая игра. Нажмите «Бросить кости».";
            Log("Начата новая игра.");
        }

        private void Client_RollCompleted(int[] values)
        {
            Post(delegate { FinishRoll(values); });
        }

        private void Client_RollFailed(string message)
        {
            Post(delegate
            {
                busy = false;
                rollButton.Enabled = true;
                newGameButton.Enabled = true;
                statusLabel.Text = "Не удалось получить значения. Проверьте интернет и повторите.";
                Log("Ошибка random.org: " + message);
            });
        }

        private void FinishRoll(int[] values)
        {
            bool roundFinished = game.ApplyRoll(values);
            UpdateScore();

            if (roundFinished)
            {
                Log("Бросок игрока 1: " + game.Dice1[0] + " + " + game.Dice1[1] + " = " + game.Sum1 + ".");
                Log("Бросок игрока 2: " + game.Dice2[0] + " + " + game.Dice2[1] + " = " + game.Sum2 + ".");
                Log(game.RoundResult());
                statusLabel.Text = game.RoundResult() + " Счёт " + game.Score1 + " : " + game.Score2 + ".";
                busy = false;
                rollButton.Enabled = true;
                newGameButton.Enabled = true;
                return;
            }

            if (game.Mode == GameMode.HumanVsComputer && game.Turn == 2)
            {
                Log("Вы выбросили " + game.Sum1 + ". Теперь бросает компьютер...");
                statusLabel.Text = "Ход компьютера...";
                computerTimer.Start();
                return;
            }

            busy = false;
            rollButton.Enabled = true;
            newGameButton.Enabled = true;
            statusLabel.Text = "Ход игрока " + game.Turn + ". Нажмите «Бросить кости».";
        }

        private void ComputerTimer_Tick(object sender, EventArgs e)
        {
            computerTimer.Stop();
            StartRoll();
        }

        private void UpdateScore()
        {
            scoreLabel.Text = "Счёт: " + game.Score1 + " : " + game.Score2;
        }

        private void Log(string text)
        {
            logBox.AppendText(text + Environment.NewLine);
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
                // Окно уже закрывается — обновлять нечего.
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            computerTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
