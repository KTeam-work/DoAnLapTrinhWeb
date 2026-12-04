using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;
using System;
using System.Linq;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.API
{
    // Sử dụng RoutePrefix để tự động gắn chữ /api/vouchers cho tất cả các hàm bên trong
    [RoutePrefix("api/vouchers")]
    public class VoucherApiController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // =========================================================
        // GET: /api/vouchers
        // Lấy danh sách tất cả voucher đang khả dụng (Active và còn hạn)
        // =========================================================
        [HttpGet]
        [Route("")]
        public JsonResult GetAvailableVouchers()
        {
            try
            {
                var rank = RequestAccess.IsCustomer(Session)
                    ? MembershipRules.GetAccountRank(db, RequestAccess.UserId(Session)) : "Standard";
                var vouchers = OrderRules.ActiveManualVouchers(db, DateTime.Now)
                    .Select(v => new {
                        VoucherId = v.voucher_id,
                        Code = v.code,
                        Type = v.type,
                        Value = v.value,
                        MinOrderAmount = v.min_order_amount,
                        MinimumRank = v.minimum_rank,
                        StartDate = v.start_date,
                        EndDate = v.end_date
                    }).ToList()
                    .Where(v => MembershipRules.MeetsMinimumRank(rank, v.MinimumRank)).ToList();

                // Trả về đúng chuẩn { success, message, data }
                return Json(new
                {
                    success = true,
                    message = "Lấy danh sách Voucher thành công",
                    data = vouchers
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message, data = (object)null }, JsonRequestBehavior.AllowGet);
            }
        }

        // =========================================================
        // GET: /api/vouchers/check?code={mã}&amount={tổng_tiền}
        // Kiểm tra mã giảm giá có hợp lệ với đơn hàng không
        // =========================================================
        [HttpGet]
        [Route("check")]
        public JsonResult CheckVoucher(string code, decimal amount)
        {
            var voucher = string.IsNullOrWhiteSpace(code) ? null :
                db.Vouchers.FirstOrDefault(v => !v.is_birthday && v.code == code.Trim());
            try
            {
                var rank = MembershipRules.GetAccountRank(db, RequestAccess.UserId(Session));
                var discount = OrderRules.VoucherDiscount(voucher, amount, DateTime.Now, rank);
                return Json(new
                {
                    success = true, message = "Áp dụng mã thành công!",
                    data = new { DiscountAmount = discount, VoucherId = voucher.voucher_id }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message, data = (object)null }, JsonRequestBehavior.AllowGet);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
