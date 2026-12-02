using System;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Controllers
{
    public class SizeController : Controller
    {
        private readonly QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

        public class SizeRow
        {
            public int Id { get; set; }
            public string Symbol { get; set; }
            public string Name { get; set; }
            public int ProductCount { get; set; }
        }

        public ActionResult Index()
        {
            var sizes = db.SizeDefinitions.OrderBy(s => s.id).Select(s => new SizeRow
            {
                Id = s.id,
                Symbol = s.symbol,
                Name = s.name,
                ProductCount = db.ProductSizes.Where(p => p.definition_id == s.id).Select(p => p.product_id).Distinct().Count()
            }).ToList();
            return View(sizes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string symbol, string name)
        {
            symbol = symbol?.Trim().ToUpperInvariant();
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 100 || !Regex.IsMatch(symbol ?? "", @"\A[A-Z0-9]{1,10}\z"))
                return Result("Nhập tên tối đa 100 ký tự và ký hiệu gồm 1–10 chữ cái hoặc chữ số.");

            if (db.SizeDefinitions.Any(s => s.symbol == symbol))
                return Result("Ký hiệu size này đã tồn tại.");

            db.SizeDefinitions.Add(new SizeDefinition { symbol = symbol, name = name });
            return Save("Đã thêm kích thước.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 100)
                return Result("Nhập tên kích thước tối đa 100 ký tự.");

            var size = db.SizeDefinitions.Find(id);
            if (size == null) return Result("Không tìm thấy kích thước.");
            size.name = name;
            return Save("Đã cập nhật kích thước.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var size = db.SizeDefinitions.Find(id);
            if (size == null) return Result("Không tìm thấy kích thước.");
            if (db.ProductSizes.Any(s => s.definition_id == id))
                return Result("Kích thước đang gắn với sản phẩm nên không thể xóa.");

            db.SizeDefinitions.Remove(size);
            return Save("Đã xóa kích thước.");
        }

        private ActionResult Save(string message)
        {
            try
            {
                db.SaveChanges();
                TempData["Success"] = message;
                return RedirectToAction("Index");
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Result("Không thể lưu thay đổi. Hãy kiểm tra lại ký hiệu hoặc các sản phẩm đang dùng size.");
            }
        }

        private ActionResult Result(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
