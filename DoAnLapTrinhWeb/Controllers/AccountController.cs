using System;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class AccountController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            if (RequestAccess.IsActive(Session))
            {
                if (ViewBag.ReturnUrl != null)
                {
                    return Redirect((string)ViewBag.ReturnUrl);
                }
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string Username, string Password, string returnUrl)
        {
            var redirectUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            ViewBag.ReturnUrl = redirectUrl;
            var identifier = Username?.Trim();
            if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(Password))
            {
                ModelState.AddModelError("", "Vui lòng nhập tên đăng nhập hoặc email, cùng với mật khẩu.");
                return View();
            }

            // Keep existing usernames usable if one matches another account's email.
            var user = db.Users.FirstOrDefault(x => x.username == identifier)
                ?? db.Users.FirstOrDefault(x => x.email == identifier);
            if (user == null || !AccountPasswords.Verify(Password, user.password))
            {
                ModelState.AddModelError("", "Thông tin đăng nhập không đúng.");
                return View();
            }

            if (user.status?.Trim() != "Active")
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa hoặc chưa kích hoạt.");
                return View();
            }

            if (AccountPasswords.IsLegacy(user.password))
            {
                var hash = AccountPasswords.Hash(Password);
                var updated = db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.Users SET password = @p0 WHERE user_id = @p1 AND status = 'Active' AND password COLLATE Latin1_General_100_BIN2 = @p2",
                    hash, user.user_id, user.password);
                if (updated != 1) return RedirectToAction("Login");
                user.password = hash;
            }

            var previousUserId = RequestAccess.UserId(Session);
            var cart = new CartService();
            var guestCart = previousUserId == null ? cart.GetCart().ToList() : new System.Collections.Generic.List<CartItem>();
            // Lưu session và cắt khoảng trắng đệm của NCHAR(10)
            Session["UserId"] = user.user_id.Trim();
            Session["Username"] = user.username.Trim();
            Session["FullName"] = user.full_name;
            Session["PasswordStamp"] = AccountPasswords.Fingerprint(user.password);

            string roleId = (user.role_id ?? "").Trim();
            RequestAccess.SetStorefrontPreview(Session, null);
            Session["UserRole"] = roleId;

            if (previousUserId != user.user_id.Trim())
            {
                cart.ResetSessionCart();
                if (roleId == "R03")
                {
                    try { cart.RestoreForLogin(db, user.user_id.Trim(), guestCart); }
                    catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is System.Data.Entity.Core.EntityCommandExecutionException ||
                        ex is Newtonsoft.Json.JsonException)
                    {
                        System.Diagnostics.Trace.TraceWarning("Could not restore a saved customer cart.");
                        foreach (var item in guestCart) cart.AddItem(item);
                    }
                }
            }

            // Điều hướng theo database: R01 = Admin, R02 = Staff, R03 = Customer
            if (roleId == "R01")
            {
                return RedirectToAction("Index", "Product"); // Admin vào quản lý món
            }
            else if (roleId == "R02")
            {
                return RedirectToAction("Index", "Shift");   // Staff vào ca làm việc
            }
            return redirectUrl != null ? (ActionResult)Redirect(redirectUrl) : RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult StorefrontPreview(bool enabled)
        {
            var role = enabled ? RequestAccess.Role(Session) : RequestAccess.StorefrontWorkspaceRole(Session);
            if (role != "R01" && role != "R02")
                return new HttpStatusCodeResult(403);

            RequestAccess.SetStorefrontPreview(Session, enabled ? role : null);
            Session["UserRole"] = enabled ? RequestAccess.StorefrontViewer : role;
            return RedirectToAction("Index", enabled ? "Home" : (role == "R01" ? "Dashboard" : "Shift"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            if (RequestAccess.IsActive(Session) && RequestAccess.IsCustomer(Session))
            {
                try { new CartService().SaveForLogout(db, RequestAccess.UserId(Session)); }
                catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is System.Data.Entity.Core.EntityCommandExecutionException)
                {
                    System.Diagnostics.Trace.TraceWarning("Could not save a customer cart before logout.");
                }
            }
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(string FullName, string Username, string Email, string Phone, string Password, string ConfirmPassword,
            DateTime? Birthday = null)
        {
            FullName = FullName?.Trim();
            Username = Username?.Trim();
            Email = Email?.Trim();
            Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim();
            if (string.IsNullOrEmpty(Username) || Username.Length > 50 || string.IsNullOrEmpty(Password) ||
                string.IsNullOrEmpty(FullName) || FullName.Length > 100)
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin.";
                return View();
            }

            if (!AccountEmailAddress.IsValid(Email))
            {
                ViewBag.Error = AccountEmailAddress.FormatError;
                return View();
            }

            if (Phone != null && !CustomerPhone.IsValid(Phone))
            {
                ViewBag.Error = CustomerPhone.FormatError;
                return View();
            }

            if (!ModelState.IsValidField(nameof(Birthday)) || Birthday?.Date > DateTime.Today)
            {
                ModelState[nameof(Birthday)]?.Errors.Clear();
                ModelState.AddModelError(nameof(Birthday), "Chọn ngày sinh hợp lệ và không sau hôm nay.");
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            if (!AccountPasswords.MeetsPolicy(Password))
            {
                ViewBag.Error = "Mật khẩu phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.";
                return View();
            }

            if (db.Users.Any(x => x.username == Username))
            {
                ViewBag.Error = "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.";
                return View();
            }

            if (db.Users.Any(x => x.email == Email))
            {
                ViewBag.Error = "Email này đã được đăng ký.";
                return View();
            }

            try
            {
                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    if (Phone != null && (db.Users.Any(u => u.phone == Phone) || db.Customers.Any(c => c.phone == Phone)))
                    {
                        ViewBag.Error = "Số điện thoại đã được sử dụng. Vui lòng liên hệ cửa hàng để được hỗ trợ.";
                        return View();
                    }

                    var newUser = new User
                    {
                        user_id = ("U" + Guid.NewGuid().ToString("N")).Substring(0, 10),
                        full_name = FullName,
                        username = Username,
                        password = AccountPasswords.Hash(Password),
                        email = Email,
                        phone = Phone,
                        role_id = "R03",
                        status = "Active",
                        created_at = DateTime.Now
                    };

                    db.Users.Add(newUser);
                    db.Customers.Add(new Customer
                    {
                        customer_id = OrderRules.NewId("CUS"), User = newUser, full_name = FullName,
                        email = Email, phone = Phone, birthday = Birthday?.Date, created_at = DateTime.Now
                    });
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (Exception ex) when (ex is System.Data.Entity.Infrastructure.DbUpdateException ||
                ex is System.Data.Entity.Core.EntityCommandExecutionException || ex is System.Data.SqlClient.SqlException)
            {
                ViewBag.Error = "Không thể đăng ký. Vui lòng kiểm tra tên đăng nhập, email và số điện thoại.";
                return View();
            }

            TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public ActionResult ForgotPassword(bool requested = false)
        {
            ViewBag.ResetRequested = requested;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string Email)
        {
            var cleanEmail = Email?.Trim();
            if (!AccountEmailAddress.IsValid(cleanEmail))
            {
                ModelState.AddModelError(nameof(Email), "Vui lòng nhập địa chỉ email hợp lệ.");
                return View();
            }

            if (!AccountEmail.IsConfigured || !AccountEmail.TryGetPublicSite(out var site))
            {
                ModelState.AddModelError("", "Dịch vụ đặt lại mật khẩu hiện chưa khả dụng.");
                return View();
            }

            var user = db.Users.FirstOrDefault(x => x.email == cleanEmail && x.status == "Active");
            if (user != null)
            {
                var token = AccountPasswords.CreateResetToken(user.user_id, user.password);
                var path = Url.Action("ResetPassword", "Account", new { token });
                var resetUrl = new Uri(site, path).AbsoluteUri;
                AccountEmail.Send(user.email, "LumiTea | Đặt lại mật khẩu",
                    "Bạn đã yêu cầu đặt lại mật khẩu LumiTea. Đường dẫn có hiệu lực trong 30 phút:\r\n\r\n" +
                    resetUrl + "\r\n\r\nNếu bạn không thực hiện yêu cầu này, bạn có thể bỏ qua email.\r\n\r\nLumiTea");
            }

            return RedirectToAction("ForgotPassword", new { requested = true });
        }

        [HttpGet]
        public ActionResult ResetPassword(string token)
        {
            if (!AccountPasswords.TryReadResetToken(token, out var userId, out var fingerprint))
                return new HttpStatusCodeResult(400);

            var stored = db.Users.Where(u => u.user_id == userId && u.status == "Active").Select(u => u.password).FirstOrDefault();
            if (stored == null || AccountPasswords.Fingerprint(stored) != fingerprint)
                return new HttpStatusCodeResult(400);

            ViewBag.ResetToken = token;
            ViewBag.IsInvitation = AccountPasswords.IsInvitationPending(stored);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string token, string password, string confirmPassword)
        {
            if (!AccountPasswords.TryReadResetToken(token, out var userId, out var fingerprint))
                return new HttpStatusCodeResult(400);

            var user = db.Users.FirstOrDefault(u => u.user_id == userId && u.status == "Active");
            if (user == null || AccountPasswords.Fingerprint(user.password) != fingerprint)
                return new HttpStatusCodeResult(400);

            ViewBag.ResetToken = token;
            var isInvitation = AccountPasswords.IsInvitationPending(user.password);
            ViewBag.IsInvitation = isInvitation;
            if (!AccountPasswords.MeetsPolicy(password) || password != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu cần từ 8 đến 128 ký tự, có chữ hoa, chữ thường, số và ký tự đặc biệt. Hai mật khẩu phải khớp.");
                return View();
            }

            var updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.Users SET password = @p0 WHERE user_id = @p1 AND status = 'Active' AND password COLLATE Latin1_General_100_BIN2 = @p2",
                AccountPasswords.Hash(password), userId, user.password);
            if (updated != 1) return new HttpStatusCodeResult(400);

            Session.Clear();
            Session.Abandon();
            TempData["SuccessMessage"] = isInvitation
                ? "Đã đặt mật khẩu. Bạn có thể đăng nhập bằng tên đã gửi qua email."
                : "Đã đặt lại mật khẩu. Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }
    }
}
