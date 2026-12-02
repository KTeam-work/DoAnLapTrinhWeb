using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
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
            var now = DateTime.Now;
            var today = now.Date;
            var userId = RequestAccess.UserId(Session);
            var shift = FindShift(staffShiftId, userId, today);
            if (shift == null || shift.work_date.Date != today)
            {
                TempData["Error"] = "Ca làm hôm nay không tồn tại hoặc không thuộc tài khoản của bạn.";
                return RedirectToAction("Index");
            }

            var shiftDefinition = db.Shifts.Find(shift.shift_id.Trim());
            if (shiftDefinition == null)
            {
                TempData["Error"] = "Không tìm thấy thông tin ca làm.";
                return RedirectToAction("Index");
            }

            var earliestCheckIn = shiftDefinition.start_time - TimeSpan.FromMinutes(15);
            if (now.TimeOfDay < earliestCheckIn || now.TimeOfDay > shiftDefinition.end_time)
            {
                TempData["Error"] = "Chỉ được vào ca từ 15 phút trước giờ bắt đầu đến giờ kết thúc ca.";
                return RedirectToAction("Index");
            }

            bool isLate = now.TimeOfDay >= shiftDefinition.start_time + TimeSpan.FromMinutes(5);
            int updated = db.Database.ExecuteSqlCommand(
                "UPDATE dbo.StaffShifts SET check_in = @p0 WHERE staff_shift_id = @p1 AND work_date = @p2 AND check_in IS NULL AND check_out IS NULL",
                now, shift.staff_shift_id, today);
            if (updated == 1)
                TempData["Success"] = isLate
                    ? $"Bạn đã vào ca trễ lúc {now:HH:mm:ss}."
                    : $"Vào ca thành công lúc {now:HH:mm:ss}.";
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

        private static DateTime WeekStart(DateTime day) =>
            day.Date.AddDays(-((7 + (day.DayOfWeek - DayOfWeek.Monday)) % 7));

        private static string WeekReference(DateTime day) => WeekStart(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private bool IsPublished(DateTime day)
        {
            var reference = WeekReference(day);
            return db.Notifications.Any(n => n.ReferenceType == NotificationService.ShiftWeekReference &&
                n.ReferenceId == reference && n.Title == NotificationService.PublishedWeekTitle);
        }

        private void NotifyShiftChange(StaffShift shift, string title, string message)
        {
            if (db.Users.Any(u => u.user_id == shift.user_id && u.role_id == "R02" && u.status == "Active") &&
                IsPublished(shift.work_date))
                NotificationService.Add(db, shift.user_id, title, message, "SYSTEM", WeekReference(shift.work_date),
                    NotificationService.ShiftWeekReference);
        }

        private ActionResult WeekSchedule(DateTime day) => RedirectToAction("Schedule", new { week = WeekReference(day) });

        public ActionResult Schedule(int? weekOffset, string week = null)
        {
            int offset = Math.Max(-260, Math.Min(260, weekOffset ?? 0));
            bool isAdmin = RequestAccess.IsAdmin(Session);
            string userId = RequestAccess.UserId(Session);
            DateTime baseDate = DateTime.Today.AddDays(offset * 7);
            if (DateTime.TryParseExact(week, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var requestedWeek) &&
                requestedWeek <= DateTime.MaxValue.AddDays(-7))
                baseDate = requestedWeek;

            DateTime monday = WeekStart(baseDate);
            DateTime sunday = monday.AddDays(6).Date;

            var shiftsInWeek = db.StaffShifts
                .Include(s => s.User)
                .Include(s => s.User.Role)
                .Include(s => s.Shift)
                .Where(s => DbFunctions.TruncateTime(s.work_date) >= monday && DbFunctions.TruncateTime(s.work_date) <= sunday && (isAdmin || s.user_id == userId))
                .ToList();

            ViewBag.StartOfWeek = monday;
            ViewBag.EndOfWeek = sunday;
            ViewBag.WeekOffset = (monday - WeekStart(DateTime.Today)).Days / 7;
            ViewBag.IsPublished = isAdmin && IsPublished(monday);
            ViewBag.Shifts = db.Shifts.OrderBy(s => s.start_time).ToList();
            ViewBag.Users = isAdmin ? db.Users.Where(u => u.status == "Active" && u.role_id == "R02")
                .Include(u => u.Role).ToList() : new List<User>();

            return View(shiftsInWeek);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PublishWeek(DateTime? weekStart)
        {
            if (!weekStart.HasValue) return RedirectToAction("Schedule");
            var monday = WeekStart(weekStart.Value);
            if (monday < WeekStart(DateTime.Today) || monday > DateTime.MaxValue.AddDays(-7))
            {
                TempData["Error"] = "Chỉ có thể công bố lịch từ tuần hiện tại trở đi.";
                return WeekSchedule(monday);
            }

            var nextMonday = monday.AddDays(7);
            List<StaffShift> publishedShifts = null;
            int publishedEmployeeCount = 0;
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                if (IsPublished(monday))
                {
                    TempData["Success"] = "Lịch tuần này đã được công bố.";
                    return WeekSchedule(monday);
                }

                publishedShifts = db.StaffShifts
                    .Include(s => s.User)
                    .Include(s => s.Shift)
                    .Where(s => s.work_date >= monday && s.work_date < nextMonday &&
                        s.User.status == "Active" && s.User.role_id == "R02")
                    .OrderBy(s => s.work_date)
                    .ThenBy(s => s.Shift.start_time)
                    .ToList();
                var assignments = publishedShifts.GroupBy(s => s.user_id).ToList();
                if (assignments.Count == 0)
                {
                    TempData["Error"] = "Tuần này chưa có ca cho nhân viên.";
                    return WeekSchedule(monday);
                }

                foreach (var assignment in assignments)
                    NotificationService.Add(db, assignment.Key, NotificationService.PublishedWeekTitle,
                        $"Bạn có {assignment.Count()} ca trong tuần {monday:dd/MM/yyyy}–{nextMonday.AddDays(-1):dd/MM/yyyy}.",
                        "SYSTEM", WeekReference(monday), NotificationService.ShiftWeekReference);

                db.SaveChanges();
                transaction.Commit();
                publishedEmployeeCount = assignments.Count;
            }

            var emailError = ShiftEmail.QueuePublishedWeek(monday, publishedShifts);
            TempData["Success"] = $"Đã công bố lịch tuần cho {publishedEmployeeCount} nhân viên.";
            if (emailError == null)
                TempData["Success"] += " Email lịch đã được xếp gửi.";
            else
                TempData["Error"] = $"Lịch đã công bố nhưng chưa gửi được email: {emailError}";
            return WeekSchedule(monday);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignShift(string UserId, string ShiftId, DateTime? WorkDate)
        {
            var now = DateTime.Now;
            if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(ShiftId) ||
                !WorkDate.HasValue || WorkDate.Value.Date < now.Date)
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
                    if (!db.Users.Any(u => u.user_id == UserId && u.status == "Active" && u.role_id == "R02"))
                        throw new InvalidOperationException("Chỉ có thể phân ca cho nhân viên đang hoạt động.");
                    var shift = db.Shifts.Find(ShiftId);
                    if (shift == null)
                        throw new InvalidOperationException("Ca làm không hợp lệ.");
                    if (workDate == now.Date && shift.start_time <= now.TimeOfDay)
                        throw new InvalidOperationException("Không thể phân ca trong ngày vì ca đã bắt đầu. Hãy chọn ca khác hoặc ngày khác.");
                    if (db.StaffShifts.Any(s => s.user_id == UserId && s.work_date == workDate))
                        throw new InvalidOperationException("Nhân viên đã có ca trực trong ngày này.");

                    var assignment = new StaffShift
                    {
                        staff_shift_id = OrderRules.NewId("SS"), user_id = UserId, shift_id = ShiftId,
                        work_date = workDate, created_at = DateTime.Now
                    };
                    db.StaffShifts.Add(assignment);
                    NotifyShiftChange(assignment, "Bạn được phân thêm ca", $"Ca ngày {workDate:dd/MM/yyyy} lúc {ShiftHours(shift)}.");
                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = "Đã xếp ca làm việc.";
                }
                catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
                catch (System.Data.Entity.Infrastructure.DbUpdateException) { TempData["Error"] = "Không thể phân ca. Vui lòng thử lại."; }
            }
            return WeekSchedule(workDate);
        }

        private static string ShiftHours(Shift shift) => $"{shift.start_time:hh\\:mm}–{shift.end_time:hh\\:mm}";

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeShift(string id, string shiftId)
        {
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var assignment = db.StaffShifts.Include(s => s.User).SingleOrDefault(s => s.staff_shift_id == id);
                var replacement = string.IsNullOrWhiteSpace(shiftId) ? null : db.Shifts.Find(shiftId.Trim());
                if (assignment == null || replacement == null || assignment.work_date.Date < DateTime.Today ||
                    assignment.check_in.HasValue || assignment.check_out.HasValue)
                {
                    TempData["Error"] = "Ca không tồn tại, đã qua hoặc đã chấm công.";
                    return assignment == null ? RedirectToAction("Schedule") : WeekSchedule(assignment.work_date);
                }
                if (assignment.User?.role_id?.Trim() != "R02")
                {
                    TempData["Error"] = "Chỉ có thể đổi ca cho nhân viên.";
                    return WeekSchedule(assignment.work_date);
                }

                if (assignment.shift_id.Trim() != replacement.shift_id.Trim())
                {
                    var previous = db.Shifts.Find(assignment.shift_id.Trim());
                    NotifyShiftChange(assignment, "Ca làm đã đổi giờ",
                        $"Ca ngày {assignment.work_date:dd/MM/yyyy} đổi từ {ShiftHours(previous)} sang {ShiftHours(replacement)}.");
                    assignment.shift_id = replacement.shift_id;
                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = "Đã đổi ca làm việc.";
                }
                return WeekSchedule(assignment.work_date);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteShift(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return Json(new { success = false, message = "Mã ca không hợp lệ." });
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var assignment = db.StaffShifts.SingleOrDefault(s => s.staff_shift_id == id);
                if (assignment == null || assignment.check_in.HasValue || assignment.check_out.HasValue)
                    return Json(new { success = false, message = "Ca không tồn tại hoặc đã chấm công." });

                var shift = db.Shifts.Find(assignment.shift_id.Trim());
                NotifyShiftChange(assignment, "Ca làm đã bị hủy",
                    $"Ca ngày {assignment.work_date:dd/MM/yyyy} lúc {ShiftHours(shift)} đã bị hủy.");
                db.StaffShifts.Remove(assignment);
                db.SaveChanges();
                transaction.Commit();
                return Json(new { success = true, message = "Đã hủy ca trực." });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
