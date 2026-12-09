using System;
using Practical.Price;

namespace Practical.Task3.Server
{
    // Задание 3. Серверная часть: цены на компьютерные комплектующие.
    // Сетевой обмен и учёт клиентов находятся в общем классе PriceServer.
    internal static class Program
    {
        private static void Main()
        {
            ConsoleServerUi.Run("Задание 3: UDP-сервер цен с лимитом клиентов");
        }
    }
}
