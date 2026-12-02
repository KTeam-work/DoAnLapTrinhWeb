using System.Text.RegularExpressions;

namespace DoAnLapTrinhWeb.Services
{
    public static class CustomerPhone
    {
        public const int Length = 10;
        public const string Pattern = "[0-9]{10}";
        public const string FormatError = "Số điện thoại phải có đúng 10 chữ số.";

        internal static bool IsValid(string value) => value != null && Regex.IsMatch(value, @"\A" + Pattern + @"\z");
    }
}
