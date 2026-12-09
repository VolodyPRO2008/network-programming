using System;
using Practical.Price;

namespace Practical.Task3.Client
{
    // Задание 3. Клиентская часть: запрашивает цены у UDP-сервера.
    // Аргументы необязательны: [хост] [порт] [имя клиента].
    internal static class Program
    {
        private static void Main(string[] args)
        {
            ConsoleClientUi.Run("Задание 3: UDP-сервер цен с лимитом клиентов", args);
        }
    }
}
