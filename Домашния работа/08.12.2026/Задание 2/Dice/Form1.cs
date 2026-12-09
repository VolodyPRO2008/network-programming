using System;
using System.Drawing;
using System.Windows.Forms;

namespace Module5.Dice
{
    public class Form1 : Form
    {
        private RadioButton humanHumanRadio;
        private RadioButton humanComputerRadio;
        private DiceBox dice1a;
        private DiceBox dice1b;
        private DiceBox dice2a;
        private DiceBox dice2b;
        private Label sum1Label;
        private Label sum2Label;
        private Button rollButton;
        private Button newGameButton;
        private Label scoreLabel;
        private Label statusLabel;
        private TextBox logBox;

        private RandomOrgClient client;
        private DiceGame game;
        private Random animationRandom;
        private Timer computerTimer;
        private Timer animationTimer;
        private DateTime spinStarted;
        private int spinningTurn;
        private int[] pendingValues;
        private bool pendingReady;
        private bool busy;

        public Form1()
        {
            Text = "Задание 2. Игра в кости с анимацией";
            ClientSize = new Size(760, 640);
            MinimumSize = new Size(690, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            GroupBox modeGroup = new GroupBox();
            modeGroup.Text = "Режим игры";
            modeGroup.Location = new Point(12, 10);
            modeGroup.Size = new Size(330, 72);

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
            scoreLabel.Location = new Point(370, 26);

            GroupBox player1Group = new GroupBox();
            player1Group.Text = "Игрок 1";
            player1Group.Location = new Point(12, 92);
            player1Group.Size = new Size(360, 130);

            dice1a = new DiceBox();
            dice1a.Location = new Point(20, 30);
            dice1a.Value = 1;

            dice1b = new DiceBox();
            dice1b.Location = new Point(122, 30);
            dice1b.Value = 1;

            sum1Label = new Label();
            sum1Label.Text = "Сумма: —";
            sum1Label.AutoSize = true;
            sum1Label.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            sum1Label.Location = new Point(240, 68);

            player1Group.Controls.Add(dice1a);
            player1Group.Controls.Add(dice1b);
            player1Group.Controls.Add(sum1Label);

            GroupBox player2Group = new GroupBox();
            player2Group.Text = "Игрок 2";
            player2Group.Location = new Point(386, 92);
            player2Group.Size = new Size(360, 130);

            dice2a = new DiceBox();
            dice2a.Location = new Point(20, 30);
            dice2a.Value = 1;

            dice2b = new DiceBox();
            dice2b.Location = new Point(122, 30);
            dice2b.Value = 1;

            sum2Label = new Label();
            sum2Label.Text = "Сумма: —";
            sum2Label.AutoSize = true;
            sum2Label.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            sum2Label.Location = new Point(240, 68);

            player2Group.Controls.Add(dice2a);
            player2Group.Controls.Add(dice2b);
            player2Group.Controls.Add(sum2Label);

            statusLabel = new Label();
            statusLabel.Text = "Нажмите «Бросить кости».";
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(12, 236);

            rollButton = new Button();
            rollButton.Text = "Бросить кости";
            rollButton.Location = new Point(12, 266);
            rollButton.Size = new Size(150, 32);
            rollButton.Click += RollButton_Click;

            newGameButton = new Button();
            newGameButton.Text = "Новая игра";
            newGameButton.Location = new Point(175, 266);
            newGameButton.Size = new Size(150, 32);
            newGameButton.Click += NewGameButton_Click;

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.Location = new Point(12, 310);
            logBox.Size = new Size(736, 318);
            logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            logBox.BackColor = Color.White;

            Controls.Add(modeGroup);
            Controls.Add(scoreLabel);
            Controls.Add(player1Group);
            Controls.Add(player2Group);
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

            animationRandom = new Random();

            animationTimer = new Timer();
            animationTimer.Interval = 60;
            animationTimer.Tick += AnimationTimer_Tick;

            computerTimer = new Timer();
            computerTimer.Interval = 900;
            computerTimer.Tick += ComputerTimer_Tick;

            UpdateScore();
            UpdateDice();
            Log("Значения костей генерирует random.org, анимация — только оформление.");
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
            UpdateDice();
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

            spinningTurn = game.Turn;
            pendingValues = null;
            pendingReady = false;
            spinStarted = DateTime.UtcNow;
            animationTimer.Start();

            client.RollAsync(2);
        }

        private void NewGameButton_Click(object sender, EventArgs e)
        {
            computerTimer.Stop();
            animationTimer.Stop();
            game.Reset();
            UpdateScore();
            UpdateDice();
            statusLabel.Text = "Новая игра. Нажмите «Бросить кости».";
            Log("Начата новая игра.");
        }

        private void Client_RollCompleted(int[] values)
        {
            Post(delegate
            {
                pendingValues = values;
                pendingReady = true;
            });
        }

        private void Client_RollFailed(string message)
        {
            Post(delegate
            {
                animationTimer.Stop();
                busy = false;
                UpdateDice();
                rollButton.Enabled = true;
                newGameButton.Enabled = true;
                statusLabel.Text = "Не удалось получить значения. Проверьте интернет и повторите.";
                Log("Ошибка random.org: " + message);
            });
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            DiceBox first = spinningTurn == 1 ? dice1a : dice2a;
            DiceBox second = spinningTurn == 1 ? dice1b : dice2b;

            first.Value = animationRandom.Next(1, 7);
            second.Value = animationRandom.Next(1, 7);

            if (spinningTurn == 1)
            {
                sum1Label.Text = "Сумма: …";
            }
            else
            {
                sum2Label.Text = "Сумма: …";
            }

            // Кость «крутится» минимум 700 мс, даже если сеть ответила раньше.
            if (pendingReady && (DateTime.UtcNow - spinStarted).TotalMilliseconds >= 700)
            {
                animationTimer.Stop();
                FinishRoll(pendingValues);
            }
        }

        private void FinishRoll(int[] values)
        {
            bool roundFinished = game.ApplyRoll(values);
            UpdateScore();
            UpdateDice();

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

        private void UpdateDice()
        {
            dice1a.Value = game.Dice1[0];
            dice1b.Value = game.Dice1[1];
            dice2a.Value = game.Dice2[0];
            dice2b.Value = game.Dice2[1];

            sum1Label.Text = "Сумма: " + game.Sum1;
            sum2Label.Text = "Сумма: " + game.Sum2;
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
                // Окно уже закрывается.
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            computerTimer.Stop();
            animationTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
