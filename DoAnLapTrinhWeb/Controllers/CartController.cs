using System;
using System.Collections.Generic;
using System.Data.Entity;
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
            var productIds = cart.Select(item => item.ProductId.Trim()).Distinct().ToArray();
            var options = db.ProductToppings.Include(t => t.Topping).Where(t =>
                productIds.Contains(t.product_id) && t.is_allowed && t.Topping.status == "Active").ToList();
            ViewBag.ToppingOptions = options.ToLookup(option => option.product_id.Trim(), option => option.Topping, StringComparer.OrdinalIgnoreCase);
            ViewBag.AvailableToppings = options.Count == 0 ? new HashSet<string>() : OrderRules.AvailableToppingIds(db,
                options.Select(option => option.Topping).Distinct().ToList(), WarehouseStockService.GetSellableIssueStock(db));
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateToppings(int index, List<string> toppingIds)
        {
            var cart = cartService.GetCart();
            if (index < 0 || index >= cart.Count) return RedirectToAction("Index");

            var item = cart[index];
            try
            {
                var updated = OrderRules.PriceItem(db, item.ProductId, item.SizeId, toppingIds, item.Quantity, item.Note);
                cartService.UpdateItem(index, updated);
            }
            catch (InvalidOperationException ex)
            {
                TempData["CartError"] = ex.Message;
            }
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
