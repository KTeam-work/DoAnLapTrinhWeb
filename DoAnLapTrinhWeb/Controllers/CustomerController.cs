using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class CustomerController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. DANH SÁCH KHÁCH HÀNG (DẠNG GRID / COMPACT)
        // GET: Customer/Index
        public ActionResult Index()
        {
            var customers = db.Customers
                .Include(c => c.User)
                .Include(c => c.Orders)
                .OrderByDescending(c => c.created_at)
                .ToList();

            int totalCustomers = customers.Count;
            int vipCount = customers.Count(c => MembershipRules.GetRank(c.loyalty_point,
                c.Orders.Where(o => o.status == "Completed").Sum(o => (decimal?)o.total_amount) ?? 0) == "VIP");

            decimal totalRevenue = customers.SelectMany(c => c.Orders).Where(o => o.status == "Completed").Sum(o => (decimal?)o.total_amount) ?? 0;
            decimal avgSpent = totalCustomers > 0 ? (totalRevenue / totalCustomers) : 0;

            int lockedCount = customers.Count(c => c.User != null && c.User.status == "Locked");

            ViewBag.TotalCustomers = totalCustomers;
            ViewBag.VipCount = vipCount;
            ViewBag.AvgSpent = avgSpent;
            ViewBag.LockedCount = lockedCount;
            ViewBag.PendingInvitationIds = new HashSet<string>(customers
                .Where(c => AccountPasswords.IsInvitationPending(c.User?.password))
                .Select(c => c.customer_id.Trim()));

            return View(customers);
        }

        // 2. CHI TIẾT HỒ SƠ 360° CỦA KHÁCH HÀNG
        // GET: Customer/Details/CUS01
        public ActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToAction("Index");

            id = id.Trim();
            var customer = db.Customers
                .Include(c => c.User)
                .Include(c => c.Orders)
                .Include(c => c.CustomerVouchers.Select(cv => cv.Voucher))
                .FirstOrDefault(c => c.customer_id == id);

            if (customer == null) return RedirectToAction("Index");

            ViewBag.InvitationPending = AccountPasswords.IsInvitationPending(customer.User?.password);
            var now = DateTime.Now;
            ViewBag.ActiveVoucherCount = db.Vouchers.Count(v =>
                v.status == "Active" && v.start_date <= now && v.end_date >= now);
            return View(customer);
        }

        // 3. THÊM KHÁCH HÀNG MỚI (MODAL TRANG INDEX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult AddCustomer(string name, string phone, string email, DateTime? birthday, string rank)
        {
            if (!RequestAccess.IsAdmin(Session))
                rank = "Standard";

            User account;
            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    name = name?.Trim();
                    phone = phone?.Trim();
                    email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
                    if (email == null)
                        return Json(new { success = false, message = "Vui lòng nhập email để gửi thông tin đăng nhập." });
                    var error = ValidateCustomer(name, phone, email, birthday, phoneRequired: true);
                    if (error != null) return Json(new { success = false, message = error });
                    if (rank != "Standard" && rank != "Gold" && rank != "VIP")
                        return Json(new { success = false, message = "Hạng thành viên không hợp lệ." });

                    var customer = new Customer
                    {
                        customer_id = GenerateNextCustomerId(),
                        full_name = name, phone = phone, email = email, birthday = birthday?.Date,
                        loyalty_point = rank == "VIP" ? 1000 : rank == "Gold" ? 500 : 0,
                        created_at = DateTime.Now
                    };
                    db.Customers.Add(customer);
                    account = CreateCustomerAccount(customer);
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể thêm khách hàng. Vui lòng kiểm tra lại thông tin và thử lại." });
            }
            return InvitationResult(account, "Đã tạo hồ sơ và tài khoản");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SendAccountInvitation(string customerId)
        {
            if (string.IsNullOrWhiteSpace(customerId))
                return Json(new { success = false, message = "Mã khách hàng không hợp lệ." });

            User account;
            bool created;
            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    customerId = customerId.Trim();
                    var customer = db.Customers.Include(c => c.User).FirstOrDefault(c => c.customer_id == customerId);
                    if (customer == null)
                        return Json(new { success = false, message = "Không tìm thấy khách hàng." });

                    account = customer.User;
                    created = account == null;
                    if (created)
                    {
                        customer.email = customer.email?.Trim();
                        if (string.IsNullOrEmpty(customer.email))
                            return Json(new { success = false, message = "Vui lòng bổ sung email liên hệ trong hồ sơ." });
                        var error = ValidateCustomerEmail(customer.email, customer.customer_id, null);
                        if (error != null)
                            return Json(new { success = false, message = error });

                        account = CreateCustomerAccount(customer);
                        db.SaveChanges();
                    }
                    else if (account.role_id?.Trim() != "R03" || account.status != "Active" ||
                        !AccountPasswords.IsInvitationPending(account.password))
                        return Json(new { success = false, message = "Chỉ gửi lại được cho tài khoản khách hàng đang chờ đặt mật khẩu." });

                    transaction.Commit();
                }
            }
            catch (DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể tạo tài khoản. Vui lòng kiểm tra lại email." });
            }

            return InvitationResult(account, created ? "Đã tạo tài khoản cho khách hàng" : null);
        }

        private User CreateCustomerAccount(Customer customer)
        {
            var userId = OrderRules.NewId("U");
            var username = customer.customer_id.Trim();
            if (db.Users.Any(u => u.username == username))
                username += "_" + userId.Substring(1);
            var account = new User
            {
                user_id = userId, username = username, password = AccountPasswords.NewInvitationCredential(),
                role_id = "R03", status = "Active", full_name = customer.full_name,
                email = customer.email, phone = customer.phone, created_at = DateTime.Now
            };
            db.Users.Add(account);
            customer.User = account;
            customer.user_id = userId;
            return account;
        }

        private JsonResult InvitationResult(User account, string change)
        {
            var error = AccountEmail.SendInvitation(account, token => Url.Action("ResetPassword", "Account", new { token }));

            if (error == null)
                return Json(new { success = true, emailSent = true, message = "Đã gửi tên đăng nhập và liên kết đặt mật khẩu qua email." });

            var message = change == null ? error : $"{change}. Tên đăng nhập: {account.username}. {error}";
            return Json(new { success = change != null, emailSent = false, message });
        }

        // 4. CẬP NHẬT THÔNG TIN HỒ SƠ (ĐÃ BỔ SUNG THAM SỐ PHONE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateProfile(string customerId, string fullName, string phone, string email, DateTime? birthday)
        {
            var invitationEmailChanged = false;
            try
            {
                if (string.IsNullOrWhiteSpace(customerId)) return Json(new { success = false, message = "Mã khách hàng không hợp lệ." });
                customerId = customerId.Trim();

                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    var customer = db.Customers.Include(c => c.User).FirstOrDefault(c => c.customer_id == customerId);
                    if (customer == null) return Json(new { success = false, message = "Không tìm thấy khách hàng." });

                    fullName = fullName?.Trim();
                    phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
                    email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
                    var error = ValidateCustomer(fullName, phone, email, birthday, phoneRequired: true, customer: customer);
                    if (error != null) return Json(new { success = false, message = error });
                    var accountWaiting = customer.User?.role_id?.Trim() == "R03" &&
                        AccountPasswords.IsInvitationPending(customer.User.password);
                    if (accountWaiting)
                    {
                        if (email == null)
                            return Json(new { success = false, message = "Tài khoản đang chờ đặt mật khẩu cần có email đăng nhập." });
                        if (!string.Equals(customer.User.email, email, StringComparison.OrdinalIgnoreCase))
                        {
                            customer.User.email = email;
                            customer.User.password = AccountPasswords.NewInvitationCredential();
                            invitationEmailChanged = true;
                        }
                    }

                    customer.full_name = fullName;
                    customer.phone = phone;
                    customer.email = email;
                    customer.birthday = birthday?.Date;
                    if (customer.User?.role_id?.Trim() == "R03")
                    {
                        customer.User.full_name = fullName;
                        customer.User.phone = phone;
                    }
                    db.SaveChanges();
                    transaction.Commit();
                }
                return Json(new
                {
                    success = true,
                    message = invitationEmailChanged
                        ? "Đã đổi email đăng nhập. Hãy bấm Gửi lại email đặt mật khẩu để gửi liên kết mới."
                        : "Đã cập nhật hồ sơ khách hàng."
                });
            }
            catch (DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể cập nhật khách hàng. Vui lòng thử lại." });
            }
        }

        private string ValidateCustomer(string name, string phone, string email, DateTime? birthday,
            bool phoneRequired = false, Customer customer = null)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 100)
                return "Họ và tên là bắt buộc và tối đa 100 ký tự.";
            if (phoneRequired && string.IsNullOrEmpty(phone))
                return "Vui lòng nhập số điện thoại.";
            if (!string.IsNullOrEmpty(phone) && !CustomerPhone.IsValid(phone))
                return CustomerPhone.FormatError;
            if (!ModelState.IsValidField(nameof(birthday)) || birthday?.Date > DateTime.Today)
                return "Ngày sinh phải hợp lệ và không sau hôm nay.";

            var customerId = customer?.customer_id;
            var userId = customer?.user_id;
            if (!string.IsNullOrEmpty(phone) && (customer == null || customer.phone != phone) &&
                db.Customers.Any(c => c.phone == phone && (customerId == null || c.customer_id != customerId)))
                return "Số điện thoại đã gắn với khách hàng khác.";
            return ValidateCustomerEmail(email, customerId, userId,
                checkDuplicates: !string.Equals(customer?.email, email, StringComparison.OrdinalIgnoreCase));
        }

        private string ValidateCustomerEmail(string email, string customerId, string userId, bool checkDuplicates = true)
        {
            if (email == null) return null;
            if (!AccountEmailAddress.IsValid(email))
                return AccountEmailAddress.FormatError;
            if (checkDuplicates && (db.Customers.Any(c => c.email == email && (customerId == null || c.customer_id != customerId)) ||
                db.Users.Any(u => u.email == email && (userId == null || u.user_id != userId))))
                return "Email đã gắn với hồ sơ hoặc tài khoản khác.";
            return null;
        }

        // 5. CỘNG ĐIỂM TÍCH LŨY THƯỞNG (ĐÃ ĐỔI TÊN THÀNH AddLoyaltyPoints & NHẬN customerId)
        [HttpPost]
        public JsonResult AddLoyaltyPoints(string customerId, int points)
        {
            try
            {
                if (string.IsNullOrEmpty(customerId) || points <= 0)
                    return Json(new { success = false, message = "Dữ liệu điểm không hợp lệ." });

                customerId = customerId.Trim();
                var customer = db.Customers.Find(customerId);
                if (customer == null) return Json(new { success = false, message = "Không tìm thấy khách hàng." });

                customer.loyalty_point += points;
                db.SaveChanges();

                return Json(new { success = true, newPoints = customer.loyalty_point, message = $"Đã cộng {points} điểm thưởng cho khách hàng!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 6. KHÓA / MỞ KHÓA TÀI KHOẢN KHÁCH HÀNG (ĐÃ NHẬN customerId)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ToggleLock(string customerId, bool? locked)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(customerId) || !locked.HasValue)
                    return Json(new { success = false, message = "Yêu cầu khóa hoặc mở khóa không hợp lệ." });

                customerId = customerId.Trim();
                var customer = db.Customers.Include(c => c.User).FirstOrDefault(c => c.customer_id.Trim() == customerId);
                if (customer == null) return Json(new { success = false, message = "Không tìm thấy khách hàng." });

                if (customer.User?.role_id?.Trim() != "R03")
                {
                    return Json(new { success = false, message = "Khách hàng này chưa liên kết tài khoản đăng nhập hệ thống nên không thể khóa." });
                }

                var targetStatus = locked.Value ? "Locked" : "Active";
                var expectedStatus = locked.Value ? "Active" : "Locked";
                var administrator = locked.Value
                    ? AccountEmail.FindActiveAdministrator(db, RequestAccess.UserId(Session))
                    : null;
                var changed = db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.Users SET status = @p0 WHERE user_id = @p1 AND role_id = 'R03' AND status = @p2",
                    targetStatus, customer.user_id, expectedStatus);
                if (changed != 1)
                    return Json(new { success = false, message = "Trạng thái tài khoản đã thay đổi hoặc không hỗ trợ thao tác này. Vui lòng tải lại trang." });

                var emailError = locked.Value
                    ? AccountEmail.SendLockNotice(customer.User, administrator)
                    : AccountEmail.SendUnlockNotice(customer.User.email, customer.User.full_name);
                var statusMessage = locked.Value ? "Đã khóa tài khoản khách hàng." : "Đã mở khóa tài khoản khách hàng.";
                return Json(new
                {
                    success = true, emailSent = emailError == null,
                    message = statusMessage + " " + (emailError ?? "Đã gửi email thông báo đến địa chỉ đăng nhập.")
                });
            }
            catch (System.Data.SqlClient.SqlException)
            {
                return Json(new { success = false, message = "Không thể cập nhật trạng thái tài khoản. Vui lòng thử lại." });
            }
        }

        // HÀM TỰ SINH MÃ KHÁCH HÀNG: CUS01, CUS02...
        private string GenerateNextCustomerId()
        {
            var existingIds = db.Customers.Select(c => c.customer_id).ToList();
            int max = 0;
            foreach (var raw in existingIds)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string s = raw.Trim();
                if (s.StartsWith("CUS", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(s.Substring(3), out int num))
                    {
                        if (num > max) max = num;
                    }
                }
            }
            return "CUS" + (max + 1).ToString("D2");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
