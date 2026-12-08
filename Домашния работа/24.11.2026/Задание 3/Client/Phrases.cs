using System;

namespace Homework.Task3.Client
{
    // Заготовленные фразы для режима «компьютер».
    static class Phrases
    {
        static readonly Random random = new Random();

        static readonly string[] phrases =
        {
            "Привет!",
            "Как дела?",
            "Что нового?",
            "Интересно...",
            "Согласен с тобой.",
            "Не уверен, но возможно.",
            "Расскажи подробнее.",
            "Отличная идея!",
            "Понял тебя.",
            "Давай обсудим это позже.",
            "Хорошо, договорились.",
            "Мне нужно подумать."
        };

        public static string Next()
        {
            lock (random)
            {
                return phrases[random.Next(phrases.Length)];
            }
        }

        public static bool IsGoodbye(string text)
        {
            return text != null && text.Trim().ToLowerInvariant() == "bye";
        }
    }
}
