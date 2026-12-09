using System;

namespace Practical.Price
{
    // Единый текстовый протокол обмена по UDP.
    // Каждое сообщение — одна датаграмма; поля разделены символом '|'.
    // Запрос:  ТИП|клиент|номер|данные...
    // Ответ:   ТИП|номер|данные...
    // Номер запроса позволяет клиенту отличить свой ответ от запоздавшего чужого.
    public static class Msg
    {
        public const string Register = "REG";
        public const string Price = "PRICE";
        public const string List = "LIST";
        public const string Ping = "PING";
        public const string Bye = "BYE";
        public const string Kick = "KICK";

        public const string Ok = "OK";
        public const string Pong = "PONG";
        public const string Error = "ERR";

        public const string ErrFull = "FULL";
        public const string ErrLimit = "LIMIT";
        public const string ErrNotRegistered = "NOTREG";
        public const string ErrNoPart = "NOPART";
        public const string ErrBadRequest = "BADREQ";
        public const string ErrUnknownCommand = "UNKNOWN";

        public static string Join(params string[] fields)
        {
            return string.Join("|", fields);
        }

        public static string[] Split(string message)
        {
            return (message ?? string.Empty).Split('|');
        }

        public static string Field(string[] fields, int index)
        {
            return index >= 0 && index < fields.Length ? fields[index] : string.Empty;
        }
    }
}
