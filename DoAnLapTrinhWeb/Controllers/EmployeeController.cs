using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class EmployeeController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. DANH SÁCH NHÂN VIÊN
        // GET: Employee/Index
        public ActionResult Index()
        {
            var employees = db.Users
                .Include(u => u.Role)
                .Where(u => u.role_id == "R01" || u.role_id == "R02")
                .OrderByDescending(u => u.created_at)
                .ToList();

            ViewBag.Roles = db.Roles.Where(r => r.role_id == "R01" || r.role_id == "R02").ToList();
            ViewBag.TotalCount = employees.Count;
            ViewBag.PendingInvitationIds = new HashSet<string>(employees
                .Where(u => AccountPasswords.IsInvitationPending(u.password))
                .Select(u => u.user_id.Trim()));

            return View(employees);
        }

        // 2. THÊM MỚI NHÂN VIÊN (TỪ MODAL TRANG INDEX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(string FullName, string RoleId, string Phone, string Email, string Username)
        {
            FullName = FullName?.Trim();
            RoleId = RoleId?.Trim();
            Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim();
            Email = Email?.Trim();
            Username = Username?.Trim();

            if (string.IsNullOrEmpty(FullName) || FullName.Length > 100)
                return Json(new { success = false, message = "Họ và tên là bắt buộc và tối đa 100 ký tự." });
            if (RoleId != "R02")
                return Json(new { success = false, message = "Trang này chỉ tạo tài khoản Nhân viên." });
            if (string.IsNullOrEmpty(Email))
                return Json(new { success = false, message = "Vui lòng nhập email để gửi thông tin đăng nhập." });
            if (!AccountEmailAddress.IsValid(Email))
                return Json(new { success = false, message = AccountEmailAddress.FormatError });
            if (Phone != null && !CustomerPhone.IsValid(Phone))
                return Json(new { success = false, message = CustomerPhone.FormatError });
            if (Username != null && Username.Length > 50)
                return Json(new { success = false, message = "Tên đăng nhập tối đa 50 ký tự." });

            User account;
            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    if (db.Users.Any(u => u.email == Email) || db.Customers.Any(c => c.email == Email))
                        return Json(new { success = false, message = "Email đã tồn tại." });
                    if (Phone != null && (db.Users.Any(u => u.phone == Phone) || db.Customers.Any(c => c.phone == Phone)))
                        return Json(new { success = false, message = "Số điện thoại đã tồn tại." });

                    var userId = OrderRules.NewId("U");
                    var emailName = Email.Substring(0, Email.IndexOf('@'));
                    var finalUsername = string.IsNullOrEmpty(Username)
                        ? emailName.Substring(0, Math.Min(emailName.Length, 50)) : Username;
                    if (db.Users.Any(u => u.username == finalUsername))
                    {
                        if (!string.IsNullOrEmpty(Username))
                            return Json(new { success = false, message = "Tên đăng nhập đã tồn tại." });
                        finalUsername = emailName.Substring(0, Math.Min(emailName.Length, 40)) + "_" + userId.Substring(1);
                    }

                    account = new User
                    {
                        user_id = userId, role_id = "R02", username = finalUsername,
                        password = AccountPasswords.NewInvitationCredential(),
                        full_name = FullName, email = Email, phone = Phone, status = "Active", created_at = DateTime.Now
                    };
                    db.Users.Add(account);
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is SqlException)
            {
                return Json(new { success = false, message = "Không thể thêm nhân viên. Vui lòng thử lại." });
            }

            var error = SendInvitation(account);
            return Json(new
            {
                success = true, emailSent = error == null,
                message = $"Đã tạo tài khoản {account.username}. " +
                    (error ?? "Đã gửi tên đăng nhập và liên kết đặt mật khẩu qua email.")
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ResendInvitation(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return Json(new { success = false, message = "Mã nhân viên không hợp lệ." });

            id = id.Trim();
            var account = db.Users.FirstOrDefault(u => u.user_id == id && u.status == "Active" &&
                (u.role_id == "R01" || u.role_id == "R02"));
            if (account == null || !AccountPasswords.IsInvitationPending(account.password))
                return Json(new { success = false, message = "Chỉ gửi lại được cho tài khoản đang chờ đặt mật khẩu." });

            var error = SendInvitation(account);
            return Json(new { success = error == null, message = error ?? "Đã gửi lại email đặt mật khẩu." });
        }

        private string SendInvitation(User account) =>
            AccountEmail.SendInvitation(account, token => Url.Action("ResetPassword", "Account", new { token }));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(string id, string FullName, string Phone, string Email)
        {
            id = id?.Trim();
            FullName = FullName?.Trim();
            Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim();
            Email = Email?.Trim();

            if (string.IsNullOrWhiteSpace(id))
                return Json(new { success = false, message = "Mã nhân viên không hợp lệ." });
            if (string.IsNullOrWhiteSpace(FullName) || FullName.Length > 100)
                return Json(new { success = false, message = "Họ và tên là bắt buộc và tối đa 100 ký tự." });
            if (!AccountEmailAddress.IsValid(Email))
                return Json(new { success = false, message = AccountEmailAddress.FormatError });
            if (Phone != null && !CustomerPhone.IsValid(Phone))
                return Json(new { success = false, message = CustomerPhone.FormatError });

            var user = db.Users.FirstOrDefault(u => u.user_id == id &&
                (u.role_id == "R01" || u.role_id == "R02"));
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy tài khoản nhân viên." });

            bool resendInvitation = !string.Equals(user.email?.Trim(), Email, StringComparison.OrdinalIgnoreCase) &&
                AccountPasswords.IsInvitationPending(user.password);
            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    if (db.Users.Any(u => u.user_id != id && u.email == Email) ||
                        db.Customers.Any(c => c.email == Email))
                        return Json(new { success = false, message = "Email đã tồn tại." });
                    if (Phone != null && (db.Users.Any(u => u.user_id != id && u.phone == Phone) ||
                        db.Customers.Any(c => c.phone == Phone)))
                        return Json(new { success = false, message = "Số điện thoại đã tồn tại." });

                    user.full_name = FullName;
                    user.email = Email;
                    user.phone = Phone;
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is SqlException)
            {
                return Json(new { success = false, message = "Không thể cập nhật nhân viên. Vui lòng thử lại." });
            }

            var emailError = resendInvitation ? SendInvitation(user) : null;
            var message = $"Đã cập nhật thông tin {user.full_name}.";
            if (resendInvitation)
                message += emailError == null
                    ? " Đã gửi lại email đặt mật khẩu."
                    : $" Chưa gửi được email đặt mật khẩu: {emailError}";

            return Json(new
            {
                success = true,
                emailSent = !resendInvitation || emailError == null,
                message
            });
        }

        // 3. BẬT / TẮT TRẠNG THÁI HOẠT ĐỘNG (SWITCH TRÊN BẢNG)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ToggleStatus(string id)
        {
            if (string.IsNullOrEmpty(id)) return Json(new { success = false, message = "Mã không hợp lệ." });
            id = id.Trim();

            var user = db.Users.Find(id);
            if (user == null || (user.role_id.Trim() != "R01" && user.role_id.Trim() != "R02"))
                return Json(new { success = false, message = "Không tìm thấy nhân viên." });

            string currentUserId = Session["UserId"] != null ? Session["UserId"].ToString().Trim() : "";
            if (user.user_id.Trim() == currentUserId)
                return Json(new { success = false, message = "Bạn không thể tự khóa tài khoản đang đăng nhập!" });

            user.status = (user.status == "Active") ? "Locked" : "Active";
            bool isActive = user.status == "Active";
            User administrator;
            try
            {
                administrator = isActive ? null : AccountEmail.FindActiveAdministrator(db, currentUserId);
                db.SaveChanges();
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is SqlException)
            {
                return Json(new { success = false, message = "Không thể cập nhật trạng thái nhân viên. Vui lòng thử lại." });
            }

            var emailError = isActive
                ? AccountEmail.SendUnlockNotice(user.email, user.full_name)
                : AccountEmail.SendLockNotice(user, administrator);
            var message = emailError == null
                ? (isActive ? "Đã mở khóa tài khoản và gửi email thông báo." : "Đã tạm khóa tài khoản và gửi email thông báo.")
                : (isActive ? "Đã mở khóa tài khoản nhưng không gửi được email: " : "Đã tạm khóa tài khoản nhưng không gửi được email: ") + emailError;

            return Json(new
            {
                success = true,
                is_active = isActive,
                emailSent = emailError == null,
                message
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
