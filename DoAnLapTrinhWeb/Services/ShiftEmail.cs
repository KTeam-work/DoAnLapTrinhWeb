using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web.Hosting;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    internal static class ShiftEmail
    {
        internal static string QueuePublishedWeek(DateTime weekStart, IEnumerable<StaffShift> assignments)
        {
            var recipients = assignments
                .Where(s => s.User != null && s.Shift != null && AccountEmailAddress.IsValid(s.User.email))
                .GroupBy(s => s.user_id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    var first = group.First();
                    return new
                    {
                        Email = first.User.email.Trim(),
                        Name = first.User.full_name,
                        Shifts = group.OrderBy(s => s.work_date).ThenBy(s => s.Shift.start_time).ToList()
                    };
                })
                .ToList();

            if (recipients.Count == 0)
                return "Không có nhân viên nào có email hợp lệ để gửi lịch tuần.";
            if (!AccountEmail.IsConfigured)
                return "SMTP Gmail chưa được cấu hình.";

            var weekEnd = weekStart.Date.AddDays(6);
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(stopping =>
                {
                    int failed = 0;
                    foreach (var recipient in recipients)
                    {
                        if (stopping.IsCancellationRequested) break;

                        var body = BuildBody(recipient.Name, weekStart, weekEnd, recipient.Shifts);
                        if (AccountEmail.Send(recipient.Email,
                            $"LumiTea | Lịch làm việc tuần {weekStart:dd/MM/yyyy} - {weekEnd:dd/MM/yyyy}", body) != null)
                            failed++;
                    }

                    if (failed > 0)
                        Trace.TraceWarning("Shift schedule email delivery failed for {0} recipient(s).", failed);
                });
                return null;
            }
            catch (InvalidOperationException)
            {
                Trace.TraceWarning("Shift schedule emails could not be queued.");
                return "Không thể xếp gửi email lịch tuần.";
            }
        }

        private static string BuildBody(string name, DateTime weekStart, DateTime weekEnd, IEnumerable<StaffShift> shifts)
        {
            var shiftLines = shifts.Select(s =>
                $"- {s.work_date:dd/MM/yyyy}: {s.Shift.shift_name} ({s.Shift.start_time:hh\\:mm} - {s.Shift.end_time:hh\\:mm})");
            var greeting = string.IsNullOrWhiteSpace(name) ? "Chào bạn" : $"Chào {name}";

            return $"{greeting},\r\n\r\nLịch làm việc tuần {weekStart:dd/MM/yyyy} - {weekEnd:dd/MM/yyyy} đã được công bố." +
                $"\r\n\r\nCác ca làm của bạn:\r\n{string.Join("\r\n", shiftLines)}" +
                "\r\n\r\nVui lòng đăng nhập LumiTea để xem lịch chi tiết.\r\n\r\nLumiTea";
        }
    }
}
