using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    public static class NotificationService
    {
        internal const string OrderStatusType = "ORDER_STATUS";
        internal const string NewOrderTitle = "Có đơn hàng mới";
        internal const string ShiftWeekReference = "ShiftWeek";
        internal const string AttendanceReference = "Attendance";
        internal const string PublishedWeekTitle = "Lịch làm tuần đã được công bố";

        internal static void Add(QUANLYBANTRASUAEntities db, string userId, string title, string message,
            string type, string refId, string refType)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;
            db.Notifications.Add(new Notification
            {
                UserId = userId.Trim(), Title = title, Message = message,
                Type = string.IsNullOrEmpty(type) ? "SYSTEM" : type,
                ReferenceId = refId, ReferenceType = refType, CreatedAt = DateTime.Now
            });
        }

        internal static IQueryable<string> ActiveAdminIds(QUANLYBANTRASUAEntities db) =>
            db.Users.Where(u => u.status == "Active" && u.role_id == "R01").Select(u => u.user_id);

        internal static void AddVoucherNotice(QUANLYBANTRASUAEntities db, string userId, Voucher voucher) =>
            Add(db, userId, "LumiTea có voucher mới", VoucherTerms(voucher),
                "PROMOTION", voucher.voucher_id.Trim(), "Voucher");

        internal static string VoucherTerms(Voucher voucher)
        {
            var culture = CultureInfo.GetCultureInfo("vi-VN");
            var discount = voucher.type == "Percent" ? voucher.value.ToString("0.##", culture) + "%"
                : voucher.value.ToString("N0", culture) + " đ";
            var condition = voucher.min_order_amount == 0 ? " cho mọi giá trị đơn hàng"
                : " cho đơn từ " + voucher.min_order_amount.ToString("N0", culture) + " đ";
            var audience = voucher.minimum_rank == "Standard" ? ""
                : $" Hạng áp dụng: {MembershipRules.VoucherAudience(voucher.minimum_rank)}.";
            return $"Mã {voucher.code.Trim()} giảm {discount}{condition}. " +
                $"Áp dụng từ {voucher.start_date:dd/MM/yyyy HH:mm} đến {voucher.end_date:dd/MM/yyyy HH:mm}.{audience}";
        }

        internal static void AddLowStock(QUANLYBANTRASUAEntities db, Ingredient ingredient, decimal remaining)
        {
            foreach (var userId in ActiveAdminIds(db).ToList())
                Add(db, userId, "Nguyên liệu chạm ngưỡng tồn thấp",
                    $"{ingredient.name} còn {remaining:0.##} {ingredient.unit}.", "LOW_STOCK",
                    ingredient.ingredient_id.Trim(), "Ingredient");
        }

        internal static void CheckMissedAttendance(QUANLYBANTRASUAEntities db, DateTime now)
        {
            var cutoff = now.AddMinutes(-10);
            var earliest = now.Date.AddDays(-1);
            var cutoffDay = cutoff.Date;
            var cutoffTime = cutoff.TimeOfDay;
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var due = db.StaffShifts.Where(s => s.work_date >= earliest && s.check_in == null &&
                    (s.work_date < cutoffDay || (s.work_date == cutoffDay && s.Shift.start_time <= cutoffTime)) &&
                    s.User.role_id == "R02" && s.User.status == "Active")
                    .Select(s => new { s.staff_shift_id, s.work_date, s.User.full_name, s.Shift.start_time }).ToList();
                if (due.Count == 0) return;

                var references = due.Select(s => $"{s.work_date:yyyy-MM-dd}|{s.staff_shift_id.Trim()}").ToArray();
                var sent = db.Notifications.Where(n => n.ReferenceType == AttendanceReference && references.Contains(n.ReferenceId))
                    .Select(n => new { n.UserId, n.ReferenceId }).ToList();
                var sentKeys = new HashSet<string>(sent.Select(n => n.UserId.Trim() + "|" + n.ReferenceId));
                var admins = ActiveAdminIds(db).ToList();
                for (int i = 0; i < due.Count; i++)
                {
                    var shift = due[i];
                    foreach (var admin in admins)
                        if (!sentKeys.Contains(admin.Trim() + "|" + references[i]))
                            Add(db, admin, "Nhân viên chưa chấm công", $"{shift.full_name} chưa vào ca {shift.start_time:hh\\:mm} ngày {shift.work_date:dd/MM/yyyy}.",
                                "SYSTEM", references[i], AttendanceReference);
                }

                db.SaveChanges();
                transaction.Commit();
            }
        }

        internal static void NotifyNewOrder(string orderId)
        {
            NotifyAdmins(NewOrderTitle, "Đơn #" + orderId, OrderStatusType, orderId, "Order");
        }

        internal static void AddNewOrderNotices(QUANLYBANTRASUAEntities db, string orderId)
        {
            var notified = db.Notifications.Where(n => n.Title == NewOrderTitle && n.Type == OrderStatusType && n.ReferenceId == orderId)
                .Select(n => n.UserId);
            foreach (var userId in ActiveWorkspaceIds(db).Where(id => !notified.Contains(id)).ToList())
                Add(db, userId, NewOrderTitle, "Đơn #" + orderId, OrderStatusType, orderId, "Order");
        }

        private static IQueryable<string> ActiveWorkspaceIds(QUANLYBANTRASUAEntities db) =>
            db.Users.Where(u => u.status == "Active" && (u.role_id == "R01" || u.role_id == "R02"))
                .Select(u => u.user_id);

        /// <summary>
        /// Gửi thông báo đến một người dùng cụ thể
        /// </summary>
        public static bool Send(string userId, string title, string message, string type = "SYSTEM", string refId = null, string refType = null)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;

            try
            {
                using (var db = new QUANLYBANTRASUAEntities())
                {
                    string cleanUserId = userId.Trim();
                    if (cleanUserId.Length > 10) cleanUserId = cleanUserId.Substring(0, 10);

                    // Kiểm tra user có tồn tại không
                    var userExists = db.Users.Any(u => u.user_id.Trim() == cleanUserId);
                    if (!userExists) return false;
                    if (title == NewOrderTitle && type == OrderStatusType && refId != null &&
                        db.Notifications.Any(n => n.UserId == cleanUserId && n.Title == NewOrderTitle &&
                            n.Type == OrderStatusType && n.ReferenceId == refId)) return true;

                    Add(db, cleanUserId, title, message, type, refId, refType);
                    db.SaveChanges();
                    return true;
                }
            }
            catch
            {
                System.Diagnostics.Trace.TraceWarning("A user notification could not be saved.");
                return false;
            }
        }

        /// <summary>
        /// Gửi thông báo đến tất cả Quản trị viên (R01) và Nhân viên (R02)
        /// </summary>
        public static void NotifyAdmins(string title, string message, string type = "SYSTEM", string refId = null, string refType = null)
        {
            try
            {
                using (var db = new QUANLYBANTRASUAEntities())
                {
                    var adminUsers = ActiveWorkspaceIds(db).ToList();

                    foreach (var adminId in adminUsers)
                    {
                        Send(adminId, title, message, type, refId, refType);
                    }
                }
            }
            catch { System.Diagnostics.Trace.TraceWarning("Staff notifications could not be sent."); }
        }
    }
}
