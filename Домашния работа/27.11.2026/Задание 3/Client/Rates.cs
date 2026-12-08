using System;
using System.Globalization;

namespace Currency.Task3.Client
{
    // Курсы валют к рублю. Кросс-курс считается делением.
    static class Rates
    {
        public static readonly string[] Codes =
        {
            "USD", "EUR", "RUB", "GBP", "CNY", "JPY", "TRY", "KZT", "BYN", "UAH"
        };

        static readonly double[] ToRub =
        {
            92.5, 100.2, 1.0, 117.4, 12.7, 0.61, 2.7, 0.20, 29.5, 2.2
        };

        // Приводит код к обычному виду (EURO -> EUR).
        public static string Normalize(string code)
        {
            code = (code == null ? "" : code.Trim().ToUpperInvariant());

            if (code == "EURO")
            {
                return "EUR";
            }

            if (code == "DOLLAR")
            {
                return "USD";
            }

            return code;
        }

        public static bool Exists(string code)
        {
            return IndexOf(code) >= 0;
        }

        static int IndexOf(string code)
        {
            code = Normalize(code);

            for (int i = 0; i < Codes.Length; i++)
            {
                if (Codes[i] == code)
                {
                    return i;
                }
            }

            return -1;
        }

        // Сколько единиц to дают за одну единицу from.
        public static double Cross(string from, string to)
        {
            return ToRub[IndexOf(from)] / ToRub[IndexOf(to)];
        }

        public static string Format(string from, string to)
        {
            return "1 " + Normalize(from) + " = " + Cross(from, to).ToString("0.0000", CultureInfo.InvariantCulture) + " " + Normalize(to);
        }

        public static string Table()
        {
            string text = "";

            for (int i = 0; i < Codes.Length; i++)
            {
                if (i > 0)
                {
                    text += " | ";
                }

                text += Codes[i] + " = " + ToRub[i].ToString("0.##", CultureInfo.InvariantCulture) + " RUB";
            }

            return text;
        }
    }
}
