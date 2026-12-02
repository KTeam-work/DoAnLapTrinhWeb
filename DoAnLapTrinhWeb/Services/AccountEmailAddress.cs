using System.Text.RegularExpressions;

namespace DoAnLapTrinhWeb.Services
{
    public static class AccountEmailAddress
    {
        public const int MaxLength = 100;
        public const string Pattern = @"[^@\s]+@(?![Gg][Mm][Aa][Ii][Ll]\.(?![Cc][Oo][Mm]$))(?:[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,63}";
        public const string FormatError = "Nhập email hợp lệ, tối đa 100 ký tự. Địa chỉ Gmail phải kết thúc bằng @gmail.com.";

        internal static bool IsValid(string email) =>
            !string.IsNullOrEmpty(email) && email.Length <= MaxLength && Regex.IsMatch(email, @"\A" + Pattern + @"\z");
    }
}
