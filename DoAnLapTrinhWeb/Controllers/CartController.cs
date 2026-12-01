using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class CartController : Controller
    {
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();
        private CartService cartService = new CartService();

        // GET: Cart
        public ActionResult Index()
        {
            // Lấy giỏ hàng từ Session đẩy ra View
            var cart = cartService.GetCart();
            ViewBag.TotalAmount = cartService.GetTotalAmount();
            return View(cart);
        }

        // POST: Cart/Add
        // Nơi hứng dữ liệu từ Modal trang Menu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(string ProductId, string SizeId, List<string> ToppingIds, int Quantity, string Note)
        {
            try
            {
                var item = OrderRules.PriceItem(db, ProductId, SizeId, ToppingIds, Quantity, Note);
                cartService.AddItem(item);
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                TempData["CartError"] = ex.Message;
                return RedirectToAction("Index", "Menu");
            }
        }

        // POST: Cart/UpdateQuantity - Tăng/giảm số lượng 1 dòng trong giỏ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateQuantity(int index, int quantity)
        {
            cartService.UpdateQuantity(index, quantity);
            return RedirectToAction("Index");
        }

        // POST: Cart/Remove - Xóa 1 món khỏi giỏ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(int index)
        {
            cartService.RemoveItem(index);
            return RedirectToAction("Index");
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
