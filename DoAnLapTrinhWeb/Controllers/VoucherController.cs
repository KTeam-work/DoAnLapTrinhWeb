using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class VoucherController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. TRANG DANH SÁCH MÃ GIẢM GIÁ
        // GET: Voucher/Index
        public ActionResult Index()
        {
            var now = DateTime.Now;
            var list = db.Vouchers.OrderByDescending(v => v.start_date).ToList();

            // Thống kê số liệu KPI hiển thị đầu trang
            ViewBag.TotalCount = list.Count;
            ViewBag.ActiveCount = list.Count(v => v.status == "Active" && v.start_date <= now && v.end_date >= now);
            ViewBag.UpcomingCount = list.Count(v => v.status == "Active" && v.start_date > now);
            ViewBag.UsedCount = db.Orders.Count(o => o.voucher_id != null);

            return View(list);
        }

        // 2. TẠO MÃ GIẢM GIÁ MỚI (GỌI TỪ MODAL AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(string code, string type, decimal? value, decimal? min_order_amount, DateTime? start_date,
            DateTime? end_date, string minimumRank = "Standard", bool isBirthday = false)
        {
            code = code?.Trim();
            if (!MembershipRules.IsValidMinimumRank(minimumRank))
                return Json(new { success = false, message = "Vui lòng chọn hạng tối thiểu hợp lệ." });
            var minimum = min_order_amount.GetValueOrDefault();
            var error = ValidateCreation(code, type, value, minimum, start_date, end_date, isBirthday);
            if (error != null) return Json(new { success = false, message = error });
            code = code.ToUpperInvariant();

            Voucher voucher;
            string[] emailAddresses;
            int recipientCount;
            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    var voucherId = GenerateNextVoucherId();
                    if (db.Vouchers.Any(v => v.code == code))
                        return Json(new { success = false, message = "Mã voucher này đã tồn tại." });
                    if (voucherId == null)
                        return Json(new { success = false, message = "Đã hết mã voucher trong dãy VOU." });

                    voucher = new Voucher
                    {
                        voucher_id = voucherId, code = code, type = type, value = value.Value,
                        min_order_amount = minimum, start_date = start_date.Value,
                        end_date = isBirthday ? SqlDateTime.MaxValue.Value : end_date.Value,
                        status = "Active", minimum_rank = minimumRank, is_birthday = isBirthday
                    };
                    db.Vouchers.Add(voucher);
                    if (isBirthday)
                    {
                        db.SaveChanges();
                        transaction.Commit();
                        return Json(new { success = true, message = "Đã tạo voucher sinh nhật tự động cho các năm." });
                    }

                    var recipients = db.Users.Where(u => u.role_id == "R03" && u.status == "Active")
                        .Select(u => new
                        {
                            u.user_id, u.email,
                            Points = u.Customers.Select(c => (int?)c.loyalty_point).FirstOrDefault() ?? 0,
                            Spend = u.Customers.SelectMany(c => c.Orders).Where(o => o.status == "Completed")
                                .Sum(o => (decimal?)o.total_amount) ?? 0m
                        }).ToList()
                        .Where(u => MembershipRules.MeetsMinimumRank(MembershipRules.GetRank(u.Points, u.Spend), minimumRank))
                        .ToList();
                    foreach (var recipient in recipients)
                        NotificationService.AddVoucherNotice(db, recipient.user_id, voucher);
                    recipientCount = recipients.Count;
                    emailAddresses = recipients.Select(recipient => recipient.email).ToArray();
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is SqlException)
            {
                return Json(new { success = false, message = "Không thể tạo voucher. Vui lòng kiểm tra mã và thử lại." });
            }

            var emailResult = VoucherEmail.QueueAnnouncement(emailAddresses, voucher);
            return Json(new { success = true, message = $"Đã tạo voucher và gửi thông báo chuông cho {recipientCount} khách hàng. {emailResult}" });
        }

        private string ValidateCreation(string code, string type, decimal? value, decimal minimum, DateTime? start,
            DateTime? end, bool isBirthday)
        {
            if (string.IsNullOrEmpty(code)) return "Vui lòng nhập mã voucher.";
            if (!Regex.IsMatch(code, @"\A[A-Za-z0-9_\-]{1,30}\z"))
                return "Mã voucher tối đa 30 ký tự, chỉ gồm chữ cái không dấu, chữ số, dấu gạch ngang hoặc gạch dưới.";
            if (type != "Percent" && type != "Fixed") return "Vui lòng chọn loại giảm giá hợp lệ.";
            if (!ModelState.IsValidField("value") || !value.HasValue || value.Value <= 0)
                return "Giá trị giảm phải lớn hơn 0.";
            if (type == "Percent" && (value.Value > 100 || !OrderRules.ValidPrice(value.Value)))
                return "Mức giảm phải lớn hơn 0%, tối đa 100% và có tối đa hai chữ số thập phân.";
            if (type == "Fixed" && (!OrderRules.ValidPrice(value.Value) || value.Value != decimal.Truncate(value.Value)))
                return "Tiền giảm phải là số đồng nguyên từ 1 đến 9.999.999.999.";
            if (!ModelState.IsValidField("min_order_amount") || !OrderRules.ValidPrice(minimum) || minimum != decimal.Truncate(minimum))
                return "Đơn hàng tối thiểu phải là số đồng nguyên từ 0 đến 9.999.999.999.";
            if (type == "Fixed" && minimum > 0 && value.Value > minimum)
                return "Tiền giảm cố định không được vượt mức đơn hàng tối thiểu đã đặt.";
            if (!ModelState.IsValidField("start_date") || !start.HasValue || start.Value < SqlDateTime.MinValue.Value || start.Value > SqlDateTime.MaxValue.Value)
                return "Vui lòng chọn ngày giờ bắt đầu hợp lệ.";
            var now = DateTime.Now;
            var currentMinute = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute));
            if (start.Value < currentMinute)
                return "Ngày giờ bắt đầu phải từ thời điểm hiện tại trở đi.";
            if (isBirthday) return null;
            if (!ModelState.IsValidField("end_date") || !end.HasValue || end.Value < SqlDateTime.MinValue.Value || end.Value > SqlDateTime.MaxValue.Value)
                return "Vui lòng chọn ngày giờ kết thúc hợp lệ.";
            if (end.Value <= start.Value) return "Ngày giờ kết thúc phải sau ngày giờ bắt đầu.";
            if (end.Value <= now) return "Ngày giờ kết thúc phải ở tương lai.";
            return null;
        }

        // 3. TẠM DỪNG / KÍCH HOẠT LẠI MÃ
        [HttpPost]
        public JsonResult ToggleStatus(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id)) return Json(new { success = false, message = "Mã không hợp lệ." });
                id = id.Trim();

                var voucher = db.Vouchers.Find(id);
                if (voucher == null) return Json(new { success = false, message = "Không tìm thấy voucher." });

                voucher.status = (voucher.status == "Active") ? "Inactive" : "Active";
                db.SaveChanges();

                string msg = voucher.status == "Active" ? "Đã kích hoạt lại mã ưu đãi!" : "Đã tạm dừng mã ưu đãi!";
                return Json(new { success = true, message = msg });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 4. XÓA MÃ VOUCHER
        [HttpPost]
        public JsonResult Delete(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id)) return Json(new { success = false, message = "Mã không hợp lệ." });
                id = id.Trim();

                var voucher = db.Vouchers.Find(id);
                if (voucher == null) return Json(new { success = false, message = "Không tìm thấy voucher." });

                // Kiểm tra ràng buộc: Voucher đã có khách dùng trong Order hoặc CustomerVoucher chưa
                bool isUsed = db.Orders.Any(o => o.voucher_id == id) || db.CustomerVouchers.Any(cv => cv.voucher_id == id);
                if (isUsed)
                {
                    // Chuyển sang Inactive thay vì xóa cứng
                    voucher.status = "Inactive";
                    db.SaveChanges();
                    return Json(new { success = true, message = "Voucher này đã có lịch sử áp dụng đơn hàng nên hệ thống đã tự động chuyển sang [Tạm ngừng] để bảo toàn dữ liệu sổ sách!" });
                }

                db.Vouchers.Remove(voucher);
                db.SaveChanges();
                return Json(new { success = true, message = "Đã xóa mã voucher thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi khi xóa: " + ex.Message });
            }
        }

        // HÀM TỰ SINH MÃ VOUCHER: VOU01, VOU02...
        private string GenerateNextVoucherId()
        {
            var existingIds = db.Database.SqlQuery<string>("SELECT voucher_id FROM dbo.Vouchers WITH (UPDLOCK, HOLDLOCK)").ToList();
            int max = 0;
            foreach (var raw in existingIds)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string s = raw.Trim();
                if (s.StartsWith("VOU", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(s.Substring(3), out int num))
                    {
                        if (num > max) max = num;
                    }
                }
            }
            return max < 9999999 ? "VOU" + (max + 1).ToString("D2") : null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
