using System.Globalization;

namespace Practical.Price
{
    // Форматирование цен: в протоколе — без разделителей, на экране — с пробелами.
    public static class Money
    {
        static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

        public static string Raw(decimal price)
        {
            return price.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string Format(decimal price)
        {
            return price.ToString("N0", Russian) + " \u20BD";
        }

        public static decimal Parse(string text)
        {
            decimal price;
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                return price;
            }

            return 0m;
        }
    }
}
