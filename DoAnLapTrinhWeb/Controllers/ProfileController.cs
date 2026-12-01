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
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateProfile(string FullName, string Email, string PhoneNumber)
        {
            var user = GetCurrentUser();
            if (user == null) return RedirectToAction("Login", "Account");

            FullName = FullName?.Trim();
            Email = Email?.Trim();
            PhoneNumber = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim();

            if (string.IsNullOrWhiteSpace(FullName) || FullName.Length > 100 || string.IsNullOrWhiteSpace(Email) ||
                Email.Length > 100 || !Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ||
                (PhoneNumber != null && !Regex.IsMatch(PhoneNumber, @"\A\+?[0-9]{9,14}\z")))
            {
                TempData["ErrorMessage"] = "Họ tên và Email không được để trống.";
                return RedirectToAction("Index");
            }

            // Kiểm tra trùng lặp email với tài khoản khác
            bool emailExists = db.Users.Any(u => u.email == Email && u.user_id != user.user_id);
            if (emailExists)
            {
                TempData["ErrorMessage"] = "Email đã tồn tại trong hệ thống.";
                return RedirectToAction("Index");
            }

            var customer = db.Customers.SingleOrDefault(c => c.user_id == user.user_id);
            if (customer != null && PhoneNumber != null &&
                db.Customers.Any(c => c.phone == PhoneNumber && c.customer_id != customer.customer_id))
            {
                TempData["ErrorMessage"] = "Số điện thoại đã gắn với hồ sơ khách hàng khác.";
                return RedirectToAction("Index");
            }

            user.full_name = FullName;
            user.email = Email;
            user.phone = PhoneNumber;
            if (customer != null)
            {
                customer.full_name = FullName;
                customer.email = Email;
                customer.phone = PhoneNumber;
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

            // Kiểm tra mật khẩu mới bằng Regex
            if (!AccountPasswords.MeetsPolicy(NewPassword))
            {
                ModelState.AddModelError("", "Mật khẩu mới phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.");
                return View();
            }

            // Kiểm tra mật khẩu hiện tại
            if (!AccountPasswords.Verify(CurrentPassword, user.password))
            {
                ModelState.AddModelError("", "Mật khẩu hiện tại không đúng.");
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
