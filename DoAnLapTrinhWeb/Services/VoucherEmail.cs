using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web.Hosting;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    internal static class VoucherEmail
    {
        internal static string QueueAnnouncement(IEnumerable<string> addresses, Voucher voucher)
        {
            var recipients = addresses.Select(address => address?.Trim())
                .Where(AccountEmailAddress.IsValid).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (recipients.Count == 0)
                return "Chưa có khách hàng có email hợp lệ để gửi.";
            if (!AccountEmail.IsConfigured)
                return "SMTP Gmail chưa được cấu hình.";

            var body = BuildBody(voucher, "LumiTea vừa có voucher mới.");
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(stopping =>
                {
                    int failed = 0;
                    foreach (var email in recipients)
                    {
                        if (stopping.IsCancellationRequested) break;
                        if (AccountEmail.Send(email, "LumiTea | Voucher mới", body) != null) failed++;
                    }
                    if (failed > 0)
                        Trace.TraceWarning("Voucher SMTP delivery failed for {0} recipient(s).", failed);
                });
                return $"Đã xếp gửi email cho {recipients.Count} khách hàng.";
            }
            catch (InvalidOperationException)
            {
                Trace.TraceWarning("Voucher SMTP announcement could not be queued.");
                return "Không thể xếp gửi email voucher. Vui lòng kiểm tra dịch vụ gửi mail.";
            }
        }

        private static string BuildBody(Voucher voucher, string introduction) =>
            $"{introduction}\r\n\r\n{NotificationService.VoucherTerms(voucher)}\r\n\r\n" +
            "Nhập mã khi thanh toán trên LumiTea.\r\n\r\nLumiTea";
    }
}
