using System;
using Practical.Price;

namespace Practical.Task1.Client
{
    // Задание 1. Клиентская часть: запрашивает цены у UDP-сервера.
    // Аргументы необязательны: [хост] [порт] [имя клиента].
    internal static class Program
    {
        private static void Main(string[] args)
        {
            ConsoleClientUi.Run("Задание 1: UDP-сервер цен", args);
        }
    }
}
