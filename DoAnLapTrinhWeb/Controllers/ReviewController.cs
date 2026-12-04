using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class ReviewController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        // Public product review page; only customers with a completed order can post.
        [HttpGet]
        public ActionResult Product(string id, int page = 1, string sort = "newest")
        {
            if (string.IsNullOrWhiteSpace(id)) return HttpNotFound();

            var productId = id.Trim();
            var product = db.Products.FirstOrDefault(p => p.product_id.Trim() == productId);
            if (product == null) return HttpNotFound();

            var reviewsQuery = db.ProductReviews.Where(r => r.product_id == product.product_id);
            var reviewCount = reviewsQuery.Count();
            var averageRating = reviewCount == 0 ? 0 : reviewsQuery.Average(r => (double?)r.rating) ?? 0;
            var pageSize = 10;
            var totalPages = Math.Max(1, (int)Math.Ceiling(reviewCount / (double)pageSize));
            page = Math.Max(1, Math.Min(page, totalPages));

            switch ((sort ?? "").Trim().ToLowerInvariant())
            {
                case "highest":
                    reviewsQuery = reviewsQuery.OrderByDescending(r => r.rating).ThenByDescending(r => r.created_at);
                    sort = "highest";
                    break;
                case "lowest":
                    reviewsQuery = reviewsQuery.OrderBy(r => r.rating).ThenByDescending(r => r.created_at);
                    sort = "lowest";
                    break;
                default:
                    reviewsQuery = reviewsQuery.OrderByDescending(r => r.created_at);
                    sort = "newest";
                    break;
            }

            product.ProductReviews = reviewsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(r => r.Customer)
                .ToList();

            var userId = RequestAccess.UserId(Session);
            var customer = !RequestAccess.IsCustomer(Session) || string.IsNullOrEmpty(userId)
                ? null
                : db.Customers.FirstOrDefault(c => c.user_id == userId);
            var customerReview = customer == null ? null : db.ProductReviews.FirstOrDefault(r =>
                r.customer_id == customer.customer_id && r.product_id == product.product_id);
            var hasReviewed = customerReview != null;
            var hasCompletedPurchase = customer != null && OrderRules.OwnedOrders(db, userId).Any(o => o.status == "Completed" &&
                o.OrderDetails.Any(d => d.product_id == product.product_id));
            ViewBag.IsLoggedIn = !string.IsNullOrEmpty(userId);
            ViewBag.IsCustomer = customer != null;
            ViewBag.CanReview = hasCompletedPurchase && !hasReviewed;
            ViewBag.CanEditReview = hasCompletedPurchase && hasReviewed;
            ViewBag.HasReviewed = hasReviewed;
            ViewBag.CustomerReview = customerReview;
            ViewBag.LoginUrl = Url.Action("Login", "Account", new { returnUrl = Request.RawUrl });
            ViewBag.ReviewAverage = averageRating;
            ViewBag.ReviewCount = reviewCount;
            ViewBag.ReviewPage = page;
            ViewBag.ReviewTotalPages = totalPages;
            ViewBag.ReviewSort = sort;
            return View(product);
        }

        // GET: Review/Index
        public ActionResult Index()
        {
            try
            {
                // Lấy danh sách đánh giá từ CSDL kèm thông tin Product và Customer
                var reviews = db.ProductReviews
                    .Include(r => r.Product)
                    .Include(r => r.Customer)
                    .ToList()
                    .Select(r => new
                    {
                        Id = r.review_id != null ? r.review_id.Trim() : "",
                        Customer = r.Customer != null && !string.IsNullOrEmpty(r.Customer.full_name)
                                    ? r.Customer.full_name.Trim()
                                    : "Khách hàng ẩn danh",
                        Initial = r.Customer != null && !string.IsNullOrEmpty(r.Customer.full_name)
                                    ? string.Concat(r.Customer.full_name.Trim().Split(' ').Where(s => s.Length > 0).Select(s => s[0])).ToUpper()
                                    : "KH",
                        Product = r.Product != null && !string.IsNullOrEmpty(r.Product.name)
                                    ? r.Product.name.Trim()
                                    : "Sản phẩm",
                        Rating = r.rating,
                        Content = r.comment ?? "",
                        AdminReply = r.admin_reply ?? "",
                        Date = r.created_at != default(DateTime)
                                    ? r.created_at.ToString("dd/MM/yyyy")
                                    : DateTime.Now.ToString("dd/MM/yyyy")
                    })
                    .ToList();

                ViewBag.ReviewsList = reviews;
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.ReviewsList = new System.Collections.Generic.List<object>();
                ViewBag.Error = "Lỗi CSDL: " + ex.Message;
                return View();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reply(string reviewId, string reply)
        {
            if (string.IsNullOrWhiteSpace(reviewId) || reviewId.Trim().Length > 10 ||
                string.IsNullOrWhiteSpace(reply) || reply.Trim().Length > 500)
                return Json(new { success = false, message = "Nội dung phản hồi không hợp lệ (tối đa 500 ký tự)." });

            var review = db.ProductReviews.FirstOrDefault(r => r.review_id.Trim() == reviewId.Trim());
            if (review == null)
                return Json(new { success = false, message = "Không tìm thấy đánh giá." });

            review.admin_reply = reply.Trim();
            review.admin_reply_at = DateTime.Now;
            review.admin_reply_by = RequestAccess.UserId(Session);

            try
            {
                db.SaveChanges();
                return Json(new { success = true, message = "Đã lưu phản hồi." });
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể lưu phản hồi. Vui lòng thử lại." });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
