using System;
using System.Linq;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    public static class NotificationService
    {
        internal const string OrderStatusType = "ORDER_STATUS";

        internal static void NotifyNewOrder(string orderId)
        {
            NotifyAdmins("Có đơn hàng mới", "Đơn #" + orderId, OrderStatusType, orderId, "Order");
        }

        internal static void NotifyOrderStatus(string userId, string orderId, string title) =>
            Send(userId, title, title + " cho đơn #" + orderId + ".", OrderStatusType, orderId, "Order");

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

                    var notif = new Notification
                    {
                        UserId = cleanUserId,
                        Title = title,
                        Message = message,
                        Type = string.IsNullOrEmpty(type) ? "SYSTEM" : type,
                        ReferenceId = refId,
                        ReferenceType = refType,
                        CreatedAt = DateTime.Now,
                        ReadAt = null
                    };

                    db.Notifications.Add(notif);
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
                    var adminUsers = db.Users
                        .Where(u => u.status == "Active" && (u.role_id == "R01" || u.role_id == "R02"))
                        .Select(u => u.user_id)
                        .ToList();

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
