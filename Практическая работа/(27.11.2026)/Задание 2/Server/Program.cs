using System;
using Practical.Price;

namespace Practical.Task2.Server
{
    // Задание 2. Серверная часть: цены на компьютерные комплектующие.
    // Сетевой обмен и учёт клиентов находятся в общем классе PriceServer.
    internal static class Program
    {
        private static void Main()
        {
            ConsoleServerUi.Run("Задание 2: UDP-сервер цен с лимитом запросов");
        }
    }
}
