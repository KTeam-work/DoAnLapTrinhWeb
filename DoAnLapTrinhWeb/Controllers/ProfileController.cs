using System;
using System.Linq;
using System.Web.Mvc;
using System.Text.RegularExpressions;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class ProfileController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // Lấy user đang đăng nhập từ Session["UserId"] (giá trị là user_id kiểu string)
        private User GetCurrentUser()
        {
            if (Session["UserId"] == null) return null;
            string id = Session["UserId"].ToString();
            return db.Users.FirstOrDefault(x => x.user_id == id);
        }

        // ===== TRANG TÀI KHOẢN =====
        [HttpGet]
        public ActionResult Index()
        {
            var user = GetCurrentUser();
            if (user == null) return RedirectToAction("Login", "Account");
            var customer = user.role_id?.Trim() == "R03" ? db.Customers.SingleOrDefault(c => c.user_id == user.user_id) : null;
            return ProfileView(user, customer);
        }

        private ActionResult ProfileView(User user, Customer customer)
        {
            ViewBag.Birthday = customer?.birthday;
            if (user.role_id?.Trim() == "R03")
            {
                var points = customer?.loyalty_point ?? 0;
                var totalSpent = customer == null ? 0m : MembershipRules.GetCompletedOrderSpend(db, customer.customer_id);
                ViewBag.LoyaltyPoints = points;
                ViewBag.MembershipRank = MembershipRules.GetRank(points, totalSpent);
                ViewBag.CompletedOrderSpend = totalSpent;
            }
            return View("Index", user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateProfile(string FullName, string Email, string PhoneNumber, DateTime? Birthday = null)
        {
            var user = GetCurrentUser();
            if (user == null) return RedirectToAction("Login", "Account");

            var customer = db.Customers.SingleOrDefault(c => c.user_id == user.user_id);
            bool isCustomer = user.role_id?.Trim() == "R03";
            bool updateBirthday = isCustomer && (Birthday.HasValue || ValueProvider.GetValue(nameof(Birthday)) != null);
            if (!isCustomer) ModelState.Remove(nameof(Birthday));
            if (updateBirthday && (!ModelState.IsValidField(nameof(Birthday)) || Birthday?.Date > DateTime.Today))
            {
                ModelState[nameof(Birthday)]?.Errors.Clear();
                ModelState.AddModelError(nameof(Birthday), "Chọn ngày sinh hợp lệ và không sau hôm nay.");
            }

            FullName = FullName?.Trim();
            Email = Email?.Trim();
            PhoneNumber = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim();

            if (string.IsNullOrWhiteSpace(FullName))
                ModelState.AddModelError(nameof(FullName), "Họ và tên không được để trống.");
            else if (FullName.Length > 100)
                ModelState.AddModelError(nameof(FullName), "Họ và tên chỉ được tối đa 100 ký tự.");

            if (string.IsNullOrWhiteSpace(Email))
                ModelState.AddModelError(nameof(Email), "Email không được để trống.");
            else if (!AccountEmailAddress.IsValid(Email))
                ModelState.AddModelError(nameof(Email), AccountEmailAddress.FormatError);

            if (PhoneNumber != null)
            {
                if (isCustomer && !CustomerPhone.IsValid(PhoneNumber))
                    ModelState.AddModelError(nameof(PhoneNumber), CustomerPhone.FormatError);
                else if (!isCustomer && !Regex.IsMatch(PhoneNumber, @"\A\+?[0-9]{9,14}\z"))
                    ModelState.AddModelError(nameof(PhoneNumber), "Số điện thoại phải có 9–14 chữ số và có thể bắt đầu bằng dấu +.");
            }

            if (!ModelState.IsValid) return ProfileView(user, customer);

            // Kiểm tra trùng lặp email với tài khoản khác
            bool emailExists = db.Users.Any(u => u.email == Email && u.user_id != user.user_id);
            if (emailExists)
            {
                ModelState.AddModelError(nameof(Email), "Email đã tồn tại trong hệ thống.");
                return ProfileView(user, customer);
            }

            bool createCustomer = customer == null && updateBirthday && Birthday.HasValue;
            string customerId = customer?.customer_id;
            if ((customer != null || createCustomer) && PhoneNumber != null &&
                db.Customers.Any(c => c.phone == PhoneNumber && (customerId == null || c.customer_id != customerId)))
            {
                ModelState.AddModelError(nameof(PhoneNumber), "Số điện thoại đã gắn với hồ sơ khách hàng khác.");
                return ProfileView(user, customer);
            }

            user.full_name = FullName;
            user.email = Email;
            user.phone = PhoneNumber;
            if (createCustomer)
            {
                customer = new Customer { customer_id = OrderRules.NewId("CUS"), User = user, created_at = user.created_at };
                db.Customers.Add(customer);
            }
            if (customer != null)
            {
                customer.full_name = FullName;
                customer.email = Email;
                customer.phone = PhoneNumber;
                if (updateBirthday) customer.birthday = Birthday?.Date;
            }

            try { db.SaveChanges(); }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                TempData["ErrorMessage"] = "Không thể cập nhật. Vui lòng kiểm tra email và số điện thoại.";
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Index");
        }

        // ===== ĐỔI MẬT KHẨU =====
        [HttpGet]
        public ActionResult ChangePassword()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(string CurrentPassword, string NewPassword, string ConfirmNewPassword)
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrEmpty(NewPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin.");
                return View();
            }

            if (NewPassword != ConfirmNewPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
                return View();
            }

            // Kiểm tra mật khẩu hiện tại
            if (!AccountPasswords.Verify(CurrentPassword, user.password))
            {
                ModelState.AddModelError("", "Mật khẩu hiện tại không đúng.");
                return View();
            }

            if (string.Equals(CurrentPassword, NewPassword, System.StringComparison.Ordinal))
            {
                ModelState.AddModelError("NewPassword", "Mật khẩu mới phải khác mật khẩu hiện tại.");
                return View();
            }

            if (!AccountPasswords.MeetsPolicy(NewPassword))
            {
                ModelState.AddModelError("NewPassword", "Mật khẩu mới cần từ 8 đến 128 ký tự, có chữ hoa, chữ thường, số, ký tự đặc biệt và không có khoảng trắng.");
                return View();
            }

            // Lưu mật khẩu mới
            var hash = AccountPasswords.Hash(NewPassword);
            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.Users SET password = @p0 WHERE user_id = @p1 AND status = 'Active' AND password COLLATE Latin1_General_100_BIN2 = @p2",
                hash, user.user_id, user.password);
            if (updated != 1)
            {
                ModelState.AddModelError("", "Mật khẩu đã thay đổi. Vui lòng thử lại.");
                return View();
            }

            Session["PasswordStamp"] = AccountPasswords.Fingerprint(hash);
            TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
