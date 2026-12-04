using System;
using System.Configuration;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    internal static class AccountEmail
    {
        private static string Sender => Setting("LUMITEA_SMTP_USER")?.Trim();
        private static string AppPassword => Setting("LUMITEA_SMTP_APP_PASSWORD")?.Replace(" ", "");
        private static string PublicUrl => Setting("LUMITEA_PUBLIC_URL")?.Trim();

        private static string Setting(string key)
        {
            var value = Environment.GetEnvironmentVariable(key);
            return string.IsNullOrWhiteSpace(value) ? ConfigurationManager.AppSettings[key] : value;
        }

        internal static bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Sender) && !string.IsNullOrWhiteSpace(AppPassword);

        internal static bool TryGetPublicSite(out Uri site) =>
            Uri.TryCreate(PublicUrl, UriKind.Absolute, out site) &&
            site.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(site.UserInfo);

        internal static User FindActiveAdministrator(QUANLYBANTRASUAEntities db, string userId) =>
            db.Users.AsNoTracking().SingleOrDefault(u => u.user_id == userId && u.role_id == "R01" && u.status == "Active");

        internal static string SendLockNotice(User account, User administrator) =>
            Send(account.email, "LumiTea | Tài khoản của bạn đã bị khóa",
                BuildLockNotice(account.full_name, administrator?.email, administrator?.phone));

        internal static string BuildLockNotice(string name, string adminEmail, string adminPhone)
        {
            var body = new StringBuilder($"Chào {name},\r\n\r\nTài khoản LumiTea của bạn đã bị khóa.\r\n\r\n" +
                "Nếu cần kiểm tra hoặc hỗ trợ mở khóa, vui lòng liên hệ quản trị viên LumiTea.");
            if (!string.IsNullOrWhiteSpace(adminEmail))
                body.Append("\r\nEmail: ").Append(adminEmail.Trim());
            if (!string.IsNullOrWhiteSpace(adminPhone))
                body.Append("\r\nSố điện thoại: ").Append(adminPhone.Trim());
            return body.Append("\r\n\r\nLumiTea").ToString();
        }

        internal static string SendUnlockNotice(string email, string name) =>
            Send(email, "LumiTea | Tài khoản của bạn đã được mở khóa",
                $"Chào {name},\r\n\r\nTài khoản LumiTea của bạn đã được mở khóa và có thể đăng nhập trở lại.\r\n\r\nLumiTea");

        internal static string SendInvitation(User account, Func<string, string> resetPath)
        {
            if (!IsConfigured) return "SMTP Gmail chưa được cấu hình.";
            if (!TryGetPublicSite(out var site))
                return "Chưa cấu hình địa chỉ HTTPS công khai cho liên kết đặt mật khẩu.";

            var token = AccountPasswords.CreateResetToken(account.user_id, account.password, invitation: true);
            var setupUrl = new Uri(site, resetPath(token)).AbsoluteUri;
            return Send(account.email, "LumiTea | Thông tin tài khoản và đường dẫn đặt mật khẩu",
                $"Chào {account.full_name},\r\n\r\nCửa hàng LumiTea đã tạo tài khoản cho bạn.\r\n" +
                $"Tên đăng nhập: {account.username}\r\n\r\nĐặt mật khẩu trong vòng 24 giờ bằng đường dẫn sau:\r\n" +
                $"{setupUrl}\r\n\r\nSau khi lưu mật khẩu, hãy đăng nhập bằng tên ở trên.\r\n\r\nLumiTea");
        }

        internal static string Send(string email, string subject, string body)
        {
            var sender = Sender;
            var password = AppPassword;
            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(password))
                return "SMTP Gmail chưa được cấu hình.";
            if (string.IsNullOrWhiteSpace(email))
                return "Tài khoản chưa có địa chỉ email.";

            try
            {
                using (var message = new MailMessage())
                using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                {
                    message.From = new MailAddress(sender, "LumiTea");
                    message.To.Add(new MailAddress(email));
                    message.Subject = subject;
                    message.SubjectEncoding = Encoding.UTF8;
                    message.BodyEncoding = Encoding.UTF8;
                    message.Body = body;
                    smtp.EnableSsl = true;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(sender, password);
                    smtp.Timeout = 10000;
                    smtp.Send(message);
                }
                return null;
            }
            catch (Exception ex) when (ex is SmtpException || ex is FormatException || ex is ArgumentException)
            {
                Trace.TraceWarning("Account email failed: {0}", ex.GetType().Name);
                return "Không gửi được email thông báo qua SMTP.";
            }
        }
    }
}
