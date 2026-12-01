using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class ShiftController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // 1. TRẠM ĐIỂM DANH HÔM NAY
        // GET: Shift/Index
        public ActionResult Index(DateTime? date)
        {
            DateTime filterDate = (date ?? DateTime.Today).Date;
            string currentUserId = (Session["UserId"]?.ToString() ?? "").Trim();
            string userRole = (Session["UserRole"]?.ToString() ?? "").Trim();
            bool isAdmin = userRole == "R01" || userRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);

            // Tìm ca làm việc của chính nhân viên đang đăng nhập trong ngày hôm nay
            StaffShift myShiftToday = null;
            if (!string.IsNullOrEmpty(currentUserId))
            {
                myShiftToday = db.StaffShifts
                    .Include(s => s.Shift)
                    .Include(s => s.User)
                    .FirstOrDefault(s => s.user_id.Trim() == currentUserId && DbFunctions.TruncateTime(s.work_date) == filterDate);
            }
            ViewBag.MyShiftToday = myShiftToday;
            ViewBag.SelectedDate = filterDate.ToString("yyyy-MM-dd");

            // Danh sách toàn bộ ca trực trong ngày (dành cho Admin theo dõi)
            var todayShifts = db.StaffShifts
                .Include(s => s.User)
                .Include(s => s.User.Role)
                .Include(s => s.Shift)
                .Where(s => DbFunctions.TruncateTime(s.work_date) == filterDate && (isAdmin || s.user_id == currentUserId))
                .OrderBy(s => s.Shift.start_time)
                .ToList();

            return View(todayShifts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CheckIn(string staffShiftId)
        {
            var userId = RequestAccess.UserId(Session);
            var today = DateTime.Today;
            var shift = FindShift(staffShiftId, userId, today);
            if (shift == null || shift.work_date.Date != today)
            {
                TempData["Error"] = "Ca làm hôm nay không tồn tại hoặc không thuộc tài khoản của bạn.";
                return RedirectToAction("Index");
            }

            var now = DateTime.Now;
            int updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.StaffShifts SET check_in = @p0 WHERE staff_shift_id = @p1 AND work_date = @p2 AND check_in IS NULL AND check_out IS NULL",
                now, shift.staff_shift_id, today);
            if (updated == 1) TempData["Success"] = $"Vào ca thành công lúc {now:HH:mm:ss}.";
            else TempData["Error"] = "Ca này đã được chấm công hoặc đã thay đổi.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public JsonResult CheckOut(string staffShiftId)
        {
            var today = DateTime.Today;
            var shift = FindShift(staffShiftId, RequestAccess.UserId(Session), today, allowAdmin: true);
            var now = DateTime.Now;
            if (shift == null || shift.work_date.Date > today || shift.work_date.Date < today.AddDays(-1) ||
                shift.check_in == null || shift.check_in > now || shift.check_out != null)
                return Json(new { success = false, message = "Ca làm không đủ điều kiện ra ca." });

            var hours = Math.Round((decimal)(now - shift.check_in.Value).TotalHours, 2);
            int updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.StaffShifts SET check_out = @p0, total_hours = @p1 WHERE staff_shift_id = @p2 AND check_in = @p3 AND check_out IS NULL",
                now, hours, shift.staff_shift_id, shift.check_in.Value);
            return updated == 1
                ? Json(new { success = true, message = $"Ra ca lúc {now:HH:mm:ss}. Tổng thời gian: {hours} giờ." })
                : Json(new { success = false, message = "Ca này đã được cập nhật." });
        }

        private StaffShift FindShift(string staffShiftId, string userId, DateTime today, bool allowAdmin = false)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            var shifts = db.StaffShifts.AsNoTracking();
            if (string.IsNullOrWhiteSpace(staffShiftId))
            {
                var yesterday = today.AddDays(-1);
                return shifts.Where(s => s.user_id == userId && (s.work_date == today ||
                    (s.work_date == yesterday && s.check_in != null && s.check_out == null)))
                    .OrderByDescending(s => s.work_date).FirstOrDefault();
            }

            var id = staffShiftId.Trim();
            bool canManageOtherStaff = allowAdmin && RequestAccess.IsAdmin(Session);
            return shifts.FirstOrDefault(s => s.staff_shift_id == id &&
                (s.user_id == userId || (canManageOtherStaff && s.User.role_id == "R02")));
        }

        public ActionResult Schedule(int? weekOffset)
        {
            int offset = Math.Max(-260, Math.Min(260, weekOffset ?? 0));
            bool isAdmin = RequestAccess.IsAdmin(Session);
            string userId = RequestAccess.UserId(Session);
            DateTime baseDate = DateTime.Today.AddDays(offset * 7);

            int diff = (7 + (baseDate.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime monday = baseDate.AddDays(-1 * diff).Date;
            DateTime sunday = monday.AddDays(6).Date;

            var shiftsInWeek = db.StaffShifts
                .Include(s => s.User)
                .Include(s => s.User.Role)
                .Include(s => s.Shift)
                .Where(s => DbFunctions.TruncateTime(s.work_date) >= monday && DbFunctions.TruncateTime(s.work_date) <= sunday && (isAdmin || s.user_id == userId))
                .ToList();

            ViewBag.StartOfWeek = monday;
            ViewBag.EndOfWeek = sunday;
            ViewBag.WeekOffset = offset;
            ViewBag.Shifts = db.Shifts.OrderBy(s => s.start_time).ToList();
            ViewBag.Users = isAdmin ? db.Users.Where(u => u.status == "Active" && (u.role_id == "R01" || u.role_id == "R02"))
                .Include(u => u.Role).ToList() : new List<User>();

            return View(shiftsInWeek);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignShift(string UserId, string ShiftId, DateTime? WorkDate)
        {
            if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(ShiftId) ||
                !WorkDate.HasValue || WorkDate.Value.Date < DateTime.Today)
            {
                TempData["Error"] = "Chọn nhân viên, ca và ngày làm việc hợp lệ.";
                return RedirectToAction("Schedule");
            }

            UserId = UserId.Trim();
            ShiftId = ShiftId.Trim();
            var workDate = WorkDate.Value.Date;
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                try
                {
                    if (!db.Users.Any(u => u.user_id == UserId && u.status == "Active" &&
                        (u.role_id == "R01" || u.role_id == "R02")) || !db.Shifts.Any(s => s.shift_id == ShiftId))
                        throw new InvalidOperationException("Nhân viên hoặc ca làm không hợp lệ.");
                    if (db.StaffShifts.Any(s => s.user_id == UserId && s.work_date == workDate))
                        throw new InvalidOperationException("Nhân viên đã có ca trực trong ngày này.");

                    db.StaffShifts.Add(new StaffShift
                    {
                        staff_shift_id = OrderRules.NewId("SS"), user_id = UserId, shift_id = ShiftId,
                        work_date = workDate, created_at = DateTime.Now
                    });
                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = "Đã xếp ca làm việc.";
                }
                catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
                catch (System.Data.Entity.Infrastructure.DbUpdateException) { TempData["Error"] = "Không thể phân ca. Vui lòng thử lại."; }
            }
            return RedirectToAction("Schedule");
        }

        [HttpPost]
        public JsonResult DeleteShift(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return Json(new { success = false, message = "Mã ca không hợp lệ." });
            var updated = db.Database.ExecuteSqlCommand(
                "DELETE FROM dbo.StaffShifts WHERE staff_shift_id = @p0 AND check_in IS NULL AND check_out IS NULL", id.Trim());
            return updated == 1
                ? Json(new { success = true, message = "Đã hủy ca trực." })
                : Json(new { success = false, message = "Ca không tồn tại hoặc đã chấm công." });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
