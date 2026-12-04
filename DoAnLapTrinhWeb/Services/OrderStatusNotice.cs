using System;
using System.Diagnostics;
using System.Linq;
using System.Web.Hosting;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Services
{
    internal sealed class OrderStatusNotice
    {
        private readonly string email;
        private readonly string orderId;
        private readonly string title;

        private OrderStatusNotice(string email, string orderId, string title)
        {
            this.email = email.Trim();
            this.orderId = orderId;
            this.title = title;
        }

        internal static OrderStatusNotice Add(QUANLYBANTRASUAEntities db, Order order, string previousStatus)
        {
            if (string.IsNullOrWhiteSpace(previousStatus) || previousStatus.Trim() == order.status?.Trim()) return null;

            string title;
            switch (order.status?.Trim())
            {
                case "Confirmed": title = "Đơn hàng đã được xác nhận"; break;
                case "Preparing": title = "Đơn hàng đang pha chế"; break;
                case "Ready": title = "Món đã sẵn sàng để nhận tại cửa hàng"; break;
                case "Delivering": title = "Đơn hàng đang giao"; break;
                case "Completed": title = "Đơn hàng hoàn tất"; break;
                case "Cancelled": title = "Đơn hàng đã bị hủy"; break;
                default: return null;
            }

            var userId = order.user_id ?? order.Customer?.user_id;
            if (string.IsNullOrWhiteSpace(userId)) return null;

            var orderId = order.order_id.Trim();
            NotificationService.Add(db, userId, title, $"{title} cho đơn #{orderId}.", NotificationService.OrderStatusType, orderId, "Order");
            if (!string.Equals(order.source?.Trim(), "Online", StringComparison.OrdinalIgnoreCase)) return null;

            var email = db.Users.Where(u => u.user_id == userId).Select(u => u.email).SingleOrDefault();
            return AccountEmailAddress.IsValid(email?.Trim()) ? new OrderStatusNotice(email, orderId, title) : null;
        }

        internal void QueueEmail()
        {
            if (!AccountEmail.IsConfigured)
            {
                Trace.TraceWarning("Order status email was not queued for order {0}: SMTP is not configured.", orderId);
                return;
            }

            var subject = $"LumiTea | Đơn #{orderId} | {title}";
            var body = $"Chào bạn,\r\n\r\n{title} cho đơn #{orderId}.\r\n\r\n" +
                "Bạn có thể xem chi tiết trong mục Theo dõi đơn hàng trên LumiTea.\r\n\r\nLumiTea";
            try
            {
                HostingEnvironment.QueueBackgroundWorkItem(stopping =>
                {
                    if (!stopping.IsCancellationRequested && AccountEmail.Send(email, subject, body) != null)
                        Trace.TraceWarning("Order status email delivery failed for order {0}.", orderId);
                });
            }
            catch (InvalidOperationException)
            {
                Trace.TraceWarning("Order status email could not be queued for order {0}.", orderId);
            }
        }
    }
}
