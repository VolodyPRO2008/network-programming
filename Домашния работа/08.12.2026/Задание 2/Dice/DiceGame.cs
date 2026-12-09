using System;

namespace Module5.Dice
{
    public enum GameMode
    {
        HumanVsHuman,
        HumanVsComputer
    }

    // Правила игры: игроки по очереди бросают по две кости.
    // Сумма больше — раунд за игроком, при равенстве очков никто не получает.
    public class DiceGame
    {
        public GameMode Mode;
        public int Score1;
        public int Score2;
        public int Turn = 1;
        public int[] Dice1 = new int[] { 1, 1 };
        public int[] Dice2 = new int[] { 1, 1 };
        public bool Rolled1;
        public bool Rolled2;

        public int Sum1
        {
            get { return Dice1[0] + Dice1[1]; }
        }

        public int Sum2
        {
            get { return Dice2[0] + Dice2[1]; }
        }

        public void Reset()
        {
            Score1 = 0;
            Score2 = 0;
            Turn = 1;
            Dice1 = new int[] { 1, 1 };
            Dice2 = new int[] { 1, 1 };
            Rolled1 = false;
            Rolled2 = false;
        }

        // Применяет бросок к игроку, чей сейчас ход.
        // true — раунд закончен (оба игрока бросили).
        public bool ApplyRoll(int[] values)
        {
            if (values == null || values.Length < 2)
            {
                throw new ArgumentException("Нужны значения двух костей.");
            }

            if (Turn == 1)
            {
                Dice1[0] = values[0];
                Dice1[1] = values[1];
                Rolled1 = true;
            }
            else
            {
                Dice2[0] = values[0];
                Dice2[1] = values[1];
                Rolled2 = true;
            }

            if (Rolled1 && Rolled2)
            {
                if (Sum1 > Sum2)
                {
                    Score1++;
                }
                else if (Sum2 > Sum1)
                {
                    Score2++;
                }

                Rolled1 = false;
                Rolled2 = false;
                Turn = 1;

                return true;
            }

            Turn = (Turn == 1) ? 2 : 1;

            return false;
        }

        public string RoundResult()
        {
            if (Sum1 == Sum2)
            {
                return "Ничья: у обоих по " + Sum1 + ".";
            }

            int winner = Sum1 > Sum2 ? 1 : 2;

            return "Победил игрок " + winner + ": " + Math.Max(Sum1, Sum2) + " против " + Math.Min(Sum1, Sum2) + ".";
        }
    }
}
