using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class NotificationController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // =========================================================================
        // 1. GET: /Notification/GetNotifications
        // Lấy danh sách thông báo cho dropdown chuông (AJAX)
        // =========================================================================
        [HttpGet]
        public JsonResult GetNotifications(int limit = 8, string filter = "all")
        {
            try
            {
                if (!RequestAccess.IsActive(Session))
                {
                    return Json(new { success = true, unreadCount = 0, data = new List<object>() }, JsonRequestBehavior.AllowGet);
                }
                string userId = RequestAccess.UserId(Session);

                string role = (Session["UserRole"]?.ToString() ?? "").Trim();
                bool isAdminOrStaff = (role == "R01" || role == "R02");

                // Truy vấn thông báo thuộc về người dùng
                var query = db.Notifications.AsQueryable();
                query = query.Where(n => n.UserId == userId);
                int totalUnread = query.Count(n => n.ReadAt == null);

                // Lọc tab "Chưa đọc" nếu người dùng chọn
                if (filter == "unread")
                {
                    query = query.Where(n => n.ReadAt == null);
                }

                var list = query
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(Math.Max(1, Math.Min(100, limit)))
                    .ToList()
                    .Select(n => new
                    {
                        Id = n.Id,
                        Title = n.Title,
                        Message = n.Message,
                        Type = n.Type ?? "System",
                        ReferenceId = n.ReferenceId,
                        ReferenceType = n.ReferenceType,
                        IsRead = n.ReadAt != null,
                        TimeAgo = FormatTimeAgo(n.CreatedAt),
                        CreatedAt = n.CreatedAt.ToString("HH:mm dd/MM/yyyy"),
                        IconInfo = GetIconInfo(n.Type),
                        Link = GetTargetLink(n.Type, n.ReferenceId, isAdminOrStaff)
                    })
                    .ToList();

                return Json(new
                {
                    success = true,
                    unreadCount = totalUnread,
                    data = list
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // =========================================================================
        // 2. POST: /Notification/MarkAsRead
        // Đánh dấu 1 thông báo là đã đọc
        // =========================================================================
        [HttpPost]
        public JsonResult MarkAsRead(int id)
        {
            try
            {
                string userId = (Session["UserId"]?.ToString() ?? "").Trim();
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Chưa đăng nhập." });
                }

                var notif = db.Notifications.FirstOrDefault(n => n.Id == id && n.UserId == userId);
                if (notif != null)
                {
                    notif.ReadAt = DateTime.Now;
                    db.SaveChanges();
                    return Json(new { success = true });
                }

                return Json(new { success = false, message = "Không tìm thấy thông báo." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // =========================================================================
        // 3. POST: /Notification/MarkAllAsRead
        // Đánh dấu tất cả thông báo của người dùng là đã đọc
        // =========================================================================
        [HttpPost]
        public JsonResult MarkAllAsRead()
        {
            try
            {
                string userId = (Session["UserId"]?.ToString() ?? "").Trim();
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Chưa đăng nhập." });
                }

                var unreadList = db.Notifications
                    .Where(n => n.UserId == userId && n.ReadAt == null)
                    .ToList();

                foreach (var item in unreadList)
                {
                    item.ReadAt = DateTime.Now;
                }

                db.SaveChanges();
                return Json(new { success = true, updatedCount = unreadList.Count });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // =========================================================================
        // 4. GET: /Notification/Index
        // Trang xem toàn bộ lịch sử thông báo
        // =========================================================================
        public ActionResult Index(string filter = "all")
        {
            string userId = (Session["UserId"]?.ToString() ?? "").Trim();
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            string role = (Session["UserRole"]?.ToString() ?? "").Trim();
            bool isAdminOrStaff = (role == "R01" || role == "R02");

            var query = db.Notifications.Where(n => n.UserId == userId);

            ViewBag.TotalUnread = query.Count(n => n.ReadAt == null);
            ViewBag.CurrentFilter = filter;

            if (filter == "unread")
            {
                query = query.Where(n => n.ReadAt == null);
            }
            else if (filter == "order")
            {
                query = query.Where(n => n.Type == NotificationService.OrderStatusType || n.Type == "Order");
            }
            else if (filter == "promo")
            {
                query = query.Where(n => n.Type == "Promotion" || n.Type == "Voucher");
            }

            var notifications = query
                .OrderByDescending(n => n.CreatedAt)
                .ToList();

            return View(notifications);
        }

        // =========================================================================
        // HÀM TIỆN ÍCH HỖ TRỢ
        // =========================================================================
        private static string FormatTimeAgo(DateTime dt)
        {
            var span = DateTime.Now - dt;
            if (span.TotalMinutes < 1) return "Vừa xong";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} phút trước";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} giờ trước";
            if (span.TotalDays < 2) return "Hôm qua " + dt.ToString("HH:mm");
            if (span.TotalDays < 7) return $"{(int)span.TotalDays} ngày trước";
            return dt.ToString("dd/MM/yyyy HH:mm");
        }

        private static object GetIconInfo(string type)
        {
            switch ((type ?? "").ToLower())
            {
                case "order_status":
                case "order":
                    return new { Icon = "bi-cup-hot-fill", Color = "#e67e22", Bg = "#fff4e6", Label = "Đơn hàng" };
                case "promotion":
                case "voucher":
                    return new { Icon = "bi-tag-fill", Color = "#e74c3c", Bg = "#fdf2f2", Label = "Khuyến mãi" };
                case "inventory":
                    return new { Icon = "bi-box-seam-fill", Color = "#f39c12", Bg = "#fef9e7", Label = "Kho hàng" };
                case "review":
                    return new { Icon = "bi-star-fill", Color = "#f1c40f", Bg = "#fffde7", Label = "Đánh giá" };
                default:
                    return new { Icon = "bi-bell-fill", Color = "#16a085", Bg = "#e8f8f5", Label = "Hệ thống" };
            }
        }

        private string GetTargetLink(string type, string refId, bool isAdminOrStaff)
        {
            switch ((type ?? "").ToLower())
            {
                case "order_status":
                case "order":
                    return string.IsNullOrWhiteSpace(refId)
                        ? Url.Action(isAdminOrStaff ? "Index" : "History", "Order")
                        : Url.Action(isAdminOrStaff ? "Details" : "Tracking", "Order", new { id = refId.Trim() });
                case "inventory":
                    return "/Ingredient/Index";
                case "voucher":
                case "promotion":
                    return isAdminOrStaff ? "/Voucher/Index" : "/Menu/Index";
                case "review":
                    return "/Review/Index";
                default:
                    return "/Notification/Index";
            }
        }

    }
}
