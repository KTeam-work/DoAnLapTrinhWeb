using DoAnLapTrinhWeb.Models;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

public class CategoryController : Controller
{
    private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();

    private string ValidateCategory(string name, string description, string status, string currentId = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return "Tên danh mục phải có từ 1 đến 100 ký tự.";
        if (description?.Length > 255)
            return "Mô tả chỉ được tối đa 255 ký tự.";
        if (status != "Active" && status != "Inactive")
            return "Trạng thái danh mục không hợp lệ.";
        if (db.Categories.Any(c => c.category_name == name && (currentId == null || c.category_id != currentId)))
            return "Tên danh mục đã tồn tại.";
        return null;
    }

    // 1. TRANG INDEX: Trả về danh sách để hiển thị
    // GET: Category/Index
    public ActionResult Index()
    {
        var categories = db.Categories.ToList();
        return View(categories);
    }

    // 2. TRANG CREATE (GET): Mở form thêm mới
    // GET: Category/Create
    public ActionResult Create()
    {
        // Tự sinh mã danh mục tiếp theo để truyền ra View nếu cần
        var lastCategory = db.Categories.OrderByDescending(c => c.category_id).FirstOrDefault();
        string nextId = "CAT0000001";
        if (lastCategory != null && !string.IsNullOrEmpty(lastCategory.category_id))
        {
            int num = int.Parse(lastCategory.category_id.Trim().Replace("CAT", "")) + 1;
            nextId = "CAT" + num.ToString("D7");
        }
        ViewBag.NextId = nextId;

        return View();
    }

    // TRANG CREATE (POST): Nhận dữ liệu từ form Create.cshtml của em gửi lên
    [HttpPost]
    public ActionResult Create(string category_id, string category_name, string description, string status)
    {
        try
        {
            category_name = category_name?.Trim();
            status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();
            var error = ValidateCategory(category_name, description, status);
            if (error != null) return Json(new { success = false, message = error });

            Category cat = new Category()
            {
                category_id = category_id != null ? category_id.Trim() : "CAT0000001",
                category_name = category_name,
                description = description,
                status = status
            };

            db.Categories.Add(cat);
            db.SaveChanges();

            // Vì code JS của em dùng window.location.href chuyển trang, ta trả về JSON hoặc Redirect
            return Json(new { success = true, redirectUrl = Url.Action("Index", "Category") });
        }
        catch (System.Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // 3. TRANG EDIT (GET): Lấy thông tin cũ đổ vào form Edit.cshtml của em
    // GET: Category/Edit?id=CAT0000001
    public ActionResult Edit(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToAction("Index");
        }

        string trimmedId = id.Trim();
        Category category = db.Categories.FirstOrDefault(c => c.category_id.Trim() == trimmedId);

        if (category == null)
        {
            return HttpNotFound();
        }

        ViewBag.CanDelete = !db.Products.Any(p => p.category_id == trimmedId);
        return View(category);
    }

    // TRANG EDIT (POST): Nhận dữ liệu cập nhật từ form Edit.cshtml của em gửi lên
    [HttpPost]
    public ActionResult Edit(string category_id, string category_name, string description, string status)
    {
        try
        {
            if (string.IsNullOrEmpty(category_id))
            {
                return Json(new { success = false, message = "Mã danh mục không hợp lệ" });
            }

            string trimmedId = category_id.Trim();
            var cat = db.Categories.FirstOrDefault(c => c.category_id.Trim() == trimmedId);

            if (cat != null)
            {
                var nextName = category_name?.Trim();
                status = status?.Trim();
                var error = ValidateCategory(nextName, description, status, trimmedId);
                if (error != null) return Json(new { success = false, message = error });

                cat.category_name = nextName;
                cat.description = description;
                cat.status = status;

                db.Entry(cat).State = EntityState.Modified;
                db.SaveChanges();

                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy danh mục cần sửa" });
        }
        catch (System.Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // 4. XÓA DANH MỤC: Nhận yêu cầu từ nút Xóa trong trang Edit của em
    [HttpPost]
    public ActionResult Delete(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return Json(new { success = false, message = "Mã danh mục không hợp lệ" });
        }

        string trimmedId = id.Trim();
        var category = db.Categories.FirstOrDefault(c => c.category_id.Trim() == trimmedId);

        if (category != null)
        {
            if (db.Products.Any(p => p.category_id == trimmedId))
                return Json(new { success = false, message = "Danh mục còn sản phẩm nên không thể xóa." });

            try
            {
                db.Categories.Remove(category);
                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                return Json(new { success = false, message = "Không thể xóa danh mục. Hãy kiểm tra các sản phẩm đang dùng danh mục này." });
            }
        }

        return Json(new { success = false, message = "Không tìm thấy danh mục" });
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
