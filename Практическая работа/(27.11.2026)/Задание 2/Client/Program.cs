using System;
using Practical.Price;

namespace Practical.Task2.Client
{
    // Задание 2. Клиентская часть: запрашивает цены у UDP-сервера.
    // Аргументы необязательны: [хост] [порт] [имя клиента].
    internal static class Program
    {
        private static void Main(string[] args)
        {
            ConsoleClientUi.Run("Задание 2: UDP-сервер цен с лимитом запросов", args);
        }
    }
}
