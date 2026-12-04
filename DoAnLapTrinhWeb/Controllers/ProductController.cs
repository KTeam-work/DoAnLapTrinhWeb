
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Services;

namespace DoAnLapTrinhWeb.Controllers
{
    public class ProductController : Controller
    {
        private const string DefaultProductImage = "~/Assets/default.jpg";
        private const int MaxProductImageBytes = 3 * 1024 * 1024;
        private QUANLYBANTRASUAEntities db = new QUANLYBANTRASUAEntities();
        // TỰ SINH MÃ SẢN PHẨM: PRD01, PRD02, PRD03...
        // =========================================================
        private string GenerateProductId()
        {
            var productIds = db.Products
                .Select(p => p.product_id)
                .ToList();

            int maxNumber = 0;

            foreach (var id in productIds)
            {
                if (string.IsNullOrWhiteSpace(id))
                    continue;

                string trimmedId = id.Trim();

                if (trimmedId.StartsWith(
                    "PRD", StringComparison.OrdinalIgnoreCase))
                {
                    string numberPart = trimmedId.Substring(3);

                    if (int.TryParse(numberPart, out int number))
                    {
                        if (number > maxNumber)
                            maxNumber = number;
                    }
                }
            }

            return "PRD" + (maxNumber + 1).ToString("D2");
        }

        public class SizePriceInput
        {
            public int DefinitionId { get; set; }
            public decimal? Price { get; set; }
        }

        private List<ProductSize> ResolveSizePrices(SizePriceInput[] sizePrices, decimal? priceS, decimal? priceM, decimal? priceL)
        {
            var definitions = db.SizeDefinitions.AsNoTracking().ToDictionary(size => size.id);
            if (sizePrices == null)
            {
                var legacy = new Dictionary<string, decimal?> { ["S"] = priceS, ["M"] = priceM, ["L"] = priceL };
                sizePrices = legacy.Where(price => price.Value.HasValue).Select(price => new SizePriceInput
                {
                    DefinitionId = definitions.Values.SingleOrDefault(size => size.symbol == price.Key)?.id ?? 0,
                    Price = price.Value
                }).ToArray();
            }

            if (!ModelState.IsValid || sizePrices.Any(size => size == null || !size.Price.HasValue || !OrderRules.ValidPrice(size.Price.Value)))
                throw new InvalidDataException("Giá size phải không âm và có tối đa hai chữ số thập phân.");
            if (sizePrices.Select(size => size.DefinitionId).Distinct().Count() != sizePrices.Length ||
                sizePrices.Any(size => !definitions.ContainsKey(size.DefinitionId)))
                throw new InvalidDataException("Có kích thước không còn tồn tại hoặc đã chọn trùng. Hãy tải lại trang.");

            return sizePrices.Select(size => new ProductSize
            {
                size_id = OrderRules.NewId("SZ"),
                definition_id = size.DefinitionId,
                size_name = definitions[size.DefinitionId].symbol,
                price_add = size.Price.Value,
                status = "Active"
            }).ToList();
        }

        // =========================================================
        // KIỂM TRA VÀ CHUẨN HÓA ĐƯỜNG DẪN ẢNH TRONG ASSETS
        // =========================================================
        private bool TryGetAssetImagePath(
            string imageUrl,
            out string savedImagePath,
            out string errorMessage)
        {
            savedImagePath = null;
            errorMessage = null;

            if (string.IsNullOrWhiteSpace(imageUrl))
                return true;

            string imageName = imageUrl.Trim()
                .Replace('\\', '/');

            if (imageName.StartsWith(
                "~/Assets/", StringComparison.OrdinalIgnoreCase))
            {
                imageName = imageName.Substring(
                    "~/Assets/".Length);
            }
            else if (imageName.StartsWith(
                "/Assets/", StringComparison.OrdinalIgnoreCase))
            {
                imageName = imageName.Substring(
                    "/Assets/".Length);
            }
            if (Path.GetFileName(imageName) != imageName || imageName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                errorMessage = "Tên ảnh không hợp lệ.";
                return false;
            }

            string extension =
                Path.GetExtension(imageName).ToLowerInvariant();

            if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }
                .Contains(extension))
            {
                errorMessage =
                    "Định dạng ảnh không được hỗ trợ.";
                return false;
            }

            string assetsPath = Server.MapPath("~/Assets");

            string physicalPath =
                Path.Combine(assetsPath, imageName);

            if (!System.IO.File.Exists(physicalPath))
            {
                errorMessage =
                    "Không tìm thấy ảnh trong thư mục Assets.";
                return false;
            }

            savedImagePath = "~/Assets/" + imageName;

            return true;
        }

        // =========================================================
        // INDEX: DANH SÁCH SẢN PHẨM, TÌM KIẾM VÀ LỌC
        // =========================================================
        public ActionResult Index(
            string keyword = "",
            string category = "",
            string status = "")
        {
            var products = db.Products
                .Include(p => p.Category)
                .Include(p => p.ProductSizes)
                .Include(p => p.ProductToppings)
                .AsQueryable();

            // TÌM KIẾM THEO MÃ HOẶC TÊN
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();

                products = products.Where(p =>
                    (p.product_id != null &&
                     p.product_id.ToLower().Contains(kw))
                    ||
                    (p.name != null &&
                     p.name.ToLower().Contains(kw)));
            }

            // LỌC THEO DANH MỤC
            if (!string.IsNullOrWhiteSpace(category))
            {
                products = products.Where(p =>
                    p.Category != null &&
                    p.Category.category_name == category);
            }

            // LỌC THEO TRẠNG THÁI
            if (!string.IsNullOrWhiteSpace(status))
            {
                string st = status.Trim().ToLower();

                if (st == "ngừng bán" ||
                    st == "ngung ban" ||
                    st == "unavailable" ||
                    st == "inactive")
                {
                    products = products.Where(p =>
                        p.status != null &&
                        (
                            p.status.Trim().ToLower() == "unavailable" ||
                            p.status.Trim().ToLower() == "inactive" ||
                            p.status.Trim().ToLower() == "ngừng bán"
                        ));
                }
                else if (st == "đang bán" ||
                         st == "dang ban" ||
                         st == "available" ||
                         st == "active")
                {
                    products = products.Where(p =>
                        p.status != null &&
                        (
                            p.status.Trim().ToLower() == "available" ||
                            p.status.Trim().ToLower() == "active" ||
                            p.status.Trim().ToLower() == "đang bán"
                        ));
                }
                else
                {
                    products = products.Where(p =>
                        p.status != null &&
                        p.status.Trim().ToLower() == st);
                }
            }

            // GỬI FILTER RA VIEW
            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.Status = status;

            ViewBag.Categories = db.Categories.ToList();
            ViewBag.SizeDefinitions = db.SizeDefinitions.AsNoTracking().OrderBy(size => size.id).ToList();
            ViewBag.ActiveToppings = db.Toppings.AsNoTracking().Where(t => t.status == "Active").OrderBy(t => t.name).ToList();
            ViewBag.ProtectedProductIds = new HashSet<string>(ProductsWithReferences().ToList().Select(id => id.Trim()), StringComparer.OrdinalIgnoreCase);

            // THỐNG KÊ
            var allProducts = db.Products.ToList();

            ViewBag.TotalProducts = allProducts.Count;

            ViewBag.ActiveProducts = allProducts.Count(p =>
                string.Equals(
                    (p.status ?? "").Trim(),
                    "Available",
                    StringComparison.OrdinalIgnoreCase));

            ViewBag.InactiveProducts = allProducts.Count(p =>
                string.Equals(
                    (p.status ?? "").Trim(),
                    "Unavailable",
                    StringComparison.OrdinalIgnoreCase));

            // MÃ SẢN PHẨM TIẾP THEO
            ViewBag.NextProductId = GenerateProductId();

            // DANH SÁCH ẢNH TRONG ASSETS
            string assetsPath = Server.MapPath("~/Assets");

            if (Directory.Exists(assetsPath))
            {
                ViewBag.ProductImages = Directory
                    .GetFiles(assetsPath)
                    .Where(file =>
                        new[] { ".jpg", ".jpeg", ".png", ".webp" }
                        .Contains(
                            Path.GetExtension(file).ToLowerInvariant()))
                    .Select(file => Path.GetFileName(file))
                    .OrderBy(file => file)
                    .ToList();
            }
            else
            {
                ViewBag.ProductImages =
                    new List<string>();
            }

            return View(products.ToList());
        }

        // =========================================================
        // CREATE: THÊM SẢN PHẨM MỚI
        // =========================================================
        [HttpPost]
        public ActionResult Create(string product_id, string name, string category_name, string description, string status,
            decimal? priceS, decimal? priceM, decimal? priceL, string toppings, HttpPostedFileBase imageFile = null,
            string image_url = null, string[] toppingIds = null, SizePriceInput[] sizePrices = null)
        {
            string uploadedPath = null;
            bool saved = false;
            try
            {
                // KIỂM TRA TÊN
                if (string.IsNullOrWhiteSpace(name))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Tên sản phẩm không được để trống."
                    });
                }

                // 1. Lấy category_id
                var categoryName = category_name?.Trim().ToLower();
                var cat = db.Categories.FirstOrDefault(c => c.category_name.Trim().ToLower() == categoryName && c.status == "Active");
                if (cat == null)
                    return Json(new { success = false, message = "Vui lòng chọn danh mục đang hoạt động." });

                var prices = ResolveSizePrices(sizePrices, priceS, priceM, priceL);

                var hasUpload = imageFile != null && (imageFile.ContentLength > 0 || !string.IsNullOrEmpty(imageFile.FileName));
                string savedImagePath = null;
                if (!hasUpload && !TryGetAssetImagePath(image_url, out savedImagePath, out var imageError))
                    return Json(new { success = false, message = imageError });

                // KIỂM TRA TRẠNG THÁI
                string productStatus =
                    string.IsNullOrWhiteSpace(status)
                    ? "Available"
                    : status.Trim();

                if (productStatus != "Available" &&
                    productStatus != "Unavailable")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Trạng thái sản phẩm không hợp lệ."
                    });
                }

                // TẠO MÃ SẢN PHẨM
                string newProductId = GenerateProductId();
                if (productStatus == "Available" && prices.Count == 0)
                    return Json(new { success = false, message = "Sản phẩm đang bán cần ít nhất một size có giá." });

                var selectedToppings = new List<Topping>();
                var requestedToppings = toppingIds ?? (string.IsNullOrWhiteSpace(toppings)
                    ? Array.Empty<string>() : toppings.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                var selection = requestedToppings.Select(value => (value ?? "").Trim().ToLowerInvariant()).Distinct().ToArray();
                if (selection.Length > 0)
                {
                    var activeToppings = db.Toppings.Where(t => t.status == "Active");
                    selectedToppings = toppingIds != null
                        ? activeToppings.Where(t => selection.Contains(t.topping_id.Trim().ToLower())).ToList()
                        : activeToppings.Where(t => selection.Contains(t.name.Trim().ToLower())).ToList();

                    if (selectedToppings.Count != selection.Length)
                        return Json(new { success = false, message = "Có topping đã ngừng bán hoặc không còn tồn tại. Hãy tải lại trang để chọn lại." });
                }

                // TẠO SẢN PHẨM
                Product newProd = new Product
                {
                    product_id = newProductId,
                    name = name.Trim(),
                    category_id = cat.category_id,
                    description = description ?? "",
                    status = productStatus,
                    image_url = savedImagePath ?? DefaultProductImage
                };

                db.Products.Add(newProd);

                foreach (var size in prices)
                    size.product_id = newProductId;
                db.ProductSizes.AddRange(prices);

                // =================================================
                // THÊM TOPPING
                // =================================================
                foreach (var topping in selectedToppings)
                {
                    db.ProductToppings.Add(new ProductTopping
                    {
                        id = OrderRules.NewId("PT"), product_id = newProductId,
                        topping_id = topping.topping_id, is_allowed = true
                    });
                }

                if (hasUpload)
                {
                    var imageUrl = "~/Assets/Products/" + Guid.NewGuid().ToString("N") + ".jpg";
                    var fullPath = Server.MapPath(imageUrl);
                    using (var image = ReadProductImage(imageFile))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                        using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
                        {
                            uploadedPath = fullPath;
                            image.Save(output, ImageFormat.Jpeg);
                        }
                    }
                    newProd.image_url = imageUrl;
                }

                db.SaveChanges();
                saved = true;
                return Json(new { success = true, message = "Thêm sản phẩm thành công!" });
            }
            catch (InvalidDataException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                string errorDetails = "";

                foreach (var validationErrors in
                    dbEx.EntityValidationErrors)
                {
                    foreach (var validationError in
                        validationErrors.ValidationErrors)
                    {
                        errorDetails +=
                            "- Cột [" +
                            validationError.PropertyName +
                            "]: " +
                            validationError.ErrorMessage +
                            "\n";
                    }
                }

                return Json(new
                {
                    success = false,
                    message =
                        "CSDL báo lỗi Validation:\n" + errorDetails
                });
            }
            catch (Exception ex)
            {
                Exception inner = ex;

                while (inner.InnerException != null)
                    inner = inner.InnerException;

                return Json(new
                {
                    success = false,
                    message = "Lỗi chi tiết: " + inner.Message
                });
            }
            finally
            {
                if (!saved && uploadedPath != null)
                {
                    try { System.IO.File.Delete(uploadedPath); }
                    catch (IOException) { System.Diagnostics.Trace.TraceWarning("Could not clean up an unused product image."); }
                    catch (UnauthorizedAccessException) { System.Diagnostics.Trace.TraceWarning("Could not clean up an unused product image."); }
                }
            }
        }

        private static Bitmap ReadProductImage(HttpPostedFileBase file)
        {
            const string invalidImage = "Ảnh sản phẩm phải là ảnh JPG hoặc PNG hợp lệ.";
            if (file.ContentLength > MaxProductImageBytes)
                throw new InvalidDataException("Ảnh sản phẩm tối đa 3 MB.");

            Image source;
            try
            {
                source = Image.FromStream(file.InputStream, useEmbeddedColorManagement: true, validateImageData: true);
            }
            catch (ArgumentException)
            {
                throw new InvalidDataException(invalidImage);
            }

            using (source)
            {
                if (!source.RawFormat.Equals(ImageFormat.Jpeg) && !source.RawFormat.Equals(ImageFormat.Png))
                    throw new InvalidDataException(invalidImage);
                if (source.Width > 6000 || source.Height > 6000 || (long)source.Width * source.Height > 24000000)
                    throw new InvalidDataException("Ảnh vượt kích thước cho phép. Vui lòng chọn ảnh nhỏ hơn.");

                var scale = Math.Min(1d, 1200d / Math.Max(source.Width, source.Height));
                var width = Math.Max(1, (int)Math.Round(source.Width * scale));
                var height = Math.Max(1, (int)Math.Round(source.Height * scale));
                var image = new Bitmap(width, height, PixelFormat.Format24bppRgb);
                try
                {
                    using (var graphics = Graphics.FromImage(image))
                    {
                        graphics.Clear(Color.White);
                        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        graphics.DrawImage(source, 0, 0, width, height);
                    }
                    return image;
                }
                catch
                {
                    image.Dispose();
                    throw;
                }
            }
        }

        // =========================================================
        // DETAILS: CHI TIẾT SẢN PHẨM
        // =========================================================
        public ActionResult Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction("Index");

            string trimmedId = id.Trim();

            var product = db.Products
                .Include(p => p.Category)
                .Include(p => p.ProductSizes)
                .Include(p => p.ProductToppings.Select(
                    pt => pt.Topping))
                .Include(p => p.ProductReviews.Select(
                    r => r.Customer))
                .FirstOrDefault(p =>
                    p.product_id.Trim() == trimmedId);

            if (product == null)
                return HttpNotFound();

            ViewBag.CanDeleteProduct = !ProductsWithReferences().Contains(trimmedId);
            ViewBag.Categories = db.Categories.ToList();
            ViewBag.SizeDefinitions = db.SizeDefinitions.AsNoTracking().OrderBy(size => size.id).ToList();
            ViewBag.ActiveToppings = db.Toppings.AsNoTracking().Where(t => t.status == "Active").OrderBy(t => t.name).ToList();

            // DANH SÁCH ẢNH ĐỂ CHỌN KHI CHỈNH SỬA
            string assetsPath = Server.MapPath("~/Assets");

            if (Directory.Exists(assetsPath))
            {
                ViewBag.ProductImages = Directory
                    .GetFiles(assetsPath)
                    .Where(file =>
                        new[] { ".jpg", ".jpeg", ".png", ".webp" }
                        .Contains(
                            Path.GetExtension(file).ToLowerInvariant()))
                    .Select(file => Path.GetFileName(file))
                    .OrderBy(file => file)
                    .ToList();
            }
            else
            {
                ViewBag.ProductImages = new List<string>();
            }

            return View(product);
        }

        // =========================================================
        // EDIT: CẬP NHẬT SẢN PHẨM, SIZE VÀ ẢNH
        // =========================================================
        [HttpPost]
        public ActionResult Edit(
            string product_id,
            string name,
            string category_name,
            string description,
            string status,
            decimal? priceS,
            decimal? priceM,
            decimal? priceL,
            string image_url,
            bool remove_image = false, SizePriceInput[] sizePrices = null, bool updateToppings = false, string[] toppingIds = null)
        {
            using (var transaction = db.Database.BeginTransaction())
            try
            {
                if (string.IsNullOrWhiteSpace(product_id))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Mã sản phẩm không hợp lệ."
                    });
                }

                string trimmedId = product_id.Trim();
                var prod = OrderRules.LockProduct(db, trimmedId);

                if (prod == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy sản phẩm cần sửa."
                    });
                }

                // KIỂM TRA TÊN
                if (string.IsNullOrWhiteSpace(name))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Tên sản phẩm không được để trống."
                    });
                }

                var trimmedName = name.Trim();
                if (trimmedName.Length > 150)
                    return Json(new { success = false, message = "Tên sản phẩm tối đa 150 ký tự." });
                if (description?.Length > 500)
                    return Json(new { success = false, message = "Mô tả sản phẩm tối đa 500 ký tự." });

                var prices = ResolveSizePrices(sizePrices, priceS, priceM, priceL);

                if (remove_image)
                {
                    prod.image_url = null;
                }
                else if (!string.IsNullOrWhiteSpace(image_url))
                {
                    string savedImagePath;
                    string imageError;

                    if (!TryGetAssetImagePath(
                        image_url,
                        out savedImagePath,
                        out imageError))
                    {
                        return Json(new
                        {
                            success = false,
                            message = imageError
                        });
                    }

                    prod.image_url = savedImagePath;
                }
                // Nếu image_url rỗng và remove_image = false
                // thì giữ nguyên ảnh cũ.

                // =================================================
                // CẬP NHẬT TÊN
                // =================================================
                prod.name = trimmedName;

                // =================================================
                // CẬP NHẬT DANH MỤC
                // =================================================
                if (!string.IsNullOrWhiteSpace(category_name))
                {
                    string categoryName = category_name.Trim();

                    var cat = db.Categories.FirstOrDefault(c =>
                        c.category_name.Trim().ToLower() ==
                        categoryName.ToLower());

                    if (cat == null)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Không tìm thấy loại sản phẩm."
                        });
                    }

                    if (cat.category_id.Trim() != prod.category_id?.Trim() && cat.status != "Active")
                        return Json(new { success = false, message = "Chỉ có thể chuyển món sang danh mục đang hoạt động." });

                    prod.category_id = cat.category_id;
                }

                // CẬP NHẬT MÔ TẢ
                prod.description = description ?? "";

                // =================================================
                // CẬP NHẬT TRẠNG THÁI
                // =================================================
                if (!string.IsNullOrWhiteSpace(status))
                {
                    status = status.Trim();

                    if (status != "Available" &&
                        status != "Unavailable")
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Trạng thái sản phẩm không hợp lệ."
                        });
                    }

                    prod.status = status;
                }

                var currentSizes = db.ProductSizes.Where(s => s.product_id == trimmedId).ToList();
                foreach (var price in prices)
                {
                    var existing = currentSizes.Where(s => s.definition_id == price.definition_id)
                        .OrderByDescending(s => s.status == "Active").ThenBy(s => s.size_id).FirstOrDefault();
                    if (existing != null)
                    {
                        existing.price_add = price.price_add;
                    }
                    else
                    {
                        price.product_id = trimmedId;
                        db.ProductSizes.Add(price);
                    }
                }

                if (prod.status == "Available" && !db.ProductSizes.Local.Any(s => s.product_id.Trim() == trimmedId && s.status == "Active"))
                    return Json(new { success = false, message = "Sản phẩm đang bán cần ít nhất một size đang sử dụng." });

                if (updateToppings) UpdateProductToppings(trimmedId, toppingIds ?? Array.Empty<string>());

                db.SaveChanges();
                transaction.Commit();
                return Json(new { success = true, message = "Cập nhật sản phẩm thành công!" });
            }
            catch (InvalidDataException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                Exception inner = ex;

                while (inner.InnerException != null)
                    inner = inner.InnerException;

                return Json(new
                {
                    success = false,
                    message = "Lỗi khi cập nhật: " + inner.Message
                });
            }
        }

        private void UpdateProductToppings(string productId, IEnumerable<string> toppingIds)
        {
            var selected = new HashSet<string>(toppingIds.Select(id => (id ?? "").Trim()), StringComparer.OrdinalIgnoreCase);
            var activeToppings = db.Toppings.Where(t => t.status == "Active").Select(t => t.topping_id).ToList()
                .ToDictionary(id => id.Trim(), StringComparer.OrdinalIgnoreCase);
            if (selected.Any(id => !activeToppings.ContainsKey(id)))
                throw new InvalidDataException("Có topping đã ngừng bán hoặc không còn tồn tại. Hãy tải lại trang để chọn lại.");

            var existing = db.ProductToppings.Where(pt => pt.product_id == productId).ToList()
                .ToDictionary(pt => pt.topping_id.Trim(), StringComparer.OrdinalIgnoreCase);

            db.ProductToppings.RemoveRange(existing.Where(entry => activeToppings.ContainsKey(entry.Key) && !selected.Contains(entry.Key))
                .Select(entry => entry.Value));
            foreach (var id in selected)
            {
                if (existing.TryGetValue(id, out var link))
                    link.is_allowed = true;
                else
                    db.ProductToppings.Add(new ProductTopping
                    {
                        id = OrderRules.NewId("PT"), product_id = productId,
                        topping_id = activeToppings[id], is_allowed = true
                    });
            }
        }

        private IQueryable<string> ProductsWithReferences() => db.OrderDetails.Select(detail => detail.product_id)
            .Union(db.ProductReviews.Select(review => review.product_id))
            .Union(db.Recipes.Select(recipe => recipe.product_id));

        [HttpPost]
        public ActionResult Delete(string id)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Mã sản phẩm không hợp lệ."
                    });
                }

                string trimmedId = id.Trim();

                var prod = db.Products.FirstOrDefault(p =>
                    p.product_id.Trim() == trimmedId);

                if (prod == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy sản phẩm cần xóa."
                    });
                }

                // KIỂM TRA ĐƠN HÀNG
                bool hasOrder = db.OrderDetails.Any(od =>
                    od.product_id.Trim() == trimmedId);

                if (hasOrder)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Không thể xóa sản phẩm vì sản phẩm đã phát sinh đơn hàng. Em có thể chuyển trạng thái sang Ngừng bán."
                    });
                }

                // KIỂM TRA ĐÁNH GIÁ
                bool hasReview = db.ProductReviews.Any(r =>
                    r.product_id.Trim() == trimmedId);

                if (hasReview)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Không thể xóa sản phẩm vì sản phẩm đã có đánh giá. Em có thể chuyển trạng thái sang Ngừng bán."
                    });
                }

                if (db.Recipes.Any(recipe => recipe.product_id == trimmedId))
                    return Json(new { success = false, message = "Sản phẩm đang có công thức. Hãy chuyển sang Ngừng bán hoặc gỡ công thức trước khi xóa." });

                // XÓA SIZE
                var sizes = db.ProductSizes
                    .Where(s =>
                        s.product_id.Trim() == trimmedId)
                    .ToList();

                db.ProductSizes.RemoveRange(sizes);

                // XÓA TOPPING LIÊN KẾT
                var toppings = db.ProductToppings
                    .Where(t =>
                        t.product_id.Trim() == trimmedId)
                    .ToList();

                db.ProductToppings.RemoveRange(toppings);

                // XÓA SẢN PHẨM
                db.Products.Remove(prod);

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Xóa sản phẩm thành công!"
                });
            }
            catch (Exception ex)
            {
                Exception inner = ex;

                while (inner.InnerException != null)
                    inner = inner.InnerException;

                return Json(new
                {
                    success = false,
                    message = "Lỗi khi xóa: " + inner.Message
                });
            }
        }

        // =========================================================
        // SUBMIT REVIEW: ĐÁNH GIÁ SẢN PHẨM
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitReview(
            string product_id,
            int rating,
            string comment)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId) || string.IsNullOrWhiteSpace(product_id) || product_id.Trim().Length > 10 || rating < 1 || rating > 5 ||
                (comment?.Length ?? 0) > 500)
                return Json(new { success = false, message = "Thông tin đánh giá không hợp lệ." });

            var productId = product_id.Trim();
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                if (!db.Products.Any(p => p.product_id == productId))
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm." });

                var customer = db.Customers.FirstOrDefault(c => c.user_id == userId);
                if (customer == null || !OrderRules.OwnedOrders(db, userId).Any(o => o.status == "Completed" &&
                    o.OrderDetails.Any(d => d.product_id == productId)))
                    return Json(new { success = false, message = "Bạn có thể đánh giá món sau khi đơn hàng hoàn tất." });

                if (db.ProductReviews.Any(r => r.customer_id == customer.customer_id && r.product_id == productId))
                    return Json(new { success = false, message = "Bạn đã đánh giá món này." });

                db.ProductReviews.Add(new ProductReview
                {
                    review_id = OrderRules.NewId("RV"), product_id = productId, customer_id = customer.customer_id,
                    rating = rating, comment = comment?.Trim() ?? "", created_at = DateTime.Now
                });
                try
                {
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Đã gửi đánh giá." });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    return Json(new { success = false, message = "Không thể lưu đánh giá. Vui lòng thử lại." });
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditReview(string product_id, int rating, string comment)
        {
            var userId = RequestAccess.UserId(Session);
            if (string.IsNullOrEmpty(userId) || string.IsNullOrWhiteSpace(product_id) ||
                product_id.Trim().Length > 10 || rating < 1 || rating > 5 || (comment?.Length ?? 0) > 500)
                return Json(new { success = false, message = "Thông tin đánh giá không hợp lệ." });

            var productId = product_id.Trim();
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var customer = db.Customers.FirstOrDefault(c => c.user_id == userId);
                if (customer == null || !db.Products.Any(p => p.product_id == productId) ||
                    !OrderRules.OwnedOrders(db, userId).Any(o => o.status == "Completed" &&
                        o.OrderDetails.Any(d => d.product_id == productId)))
                    return Json(new { success = false, message = "Bạn chỉ có thể sửa đánh giá món đã mua trong đơn hoàn tất." });

                var review = db.ProductReviews.FirstOrDefault(r =>
                    r.customer_id == customer.customer_id && r.product_id == productId);
                if (review == null)
                    return Json(new { success = false, message = "Không tìm thấy đánh giá để cập nhật." });

                var updatedComment = comment?.Trim() ?? "";
                if (review.rating == rating && string.Equals(review.comment ?? "", updatedComment, StringComparison.Ordinal))
                    return Json(new { success = true, message = "Đánh giá không có thay đổi." });

                db.Database.ExecuteSqlCommand(
                    "INSERT INTO dbo.ProductReviewEditHistory (review_id, customer_id, previous_rating, previous_comment, edited_at) " +
                    "VALUES (@p0, @p1, @p2, @p3, @p4)",
                    review.review_id, customer.customer_id, review.rating, (object)review.comment ?? DBNull.Value, DateTime.Now);

                review.rating = rating;
                review.comment = updatedComment;
                review.updated_at = DateTime.Now;
                try
                {
                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Đã cập nhật đánh giá." });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    return Json(new { success = false, message = "Không thể cập nhật đánh giá. Vui lòng thử lại." });
                }
            }
        }

        // =========================================================
        // DISPOSE DATABASE
        // =========================================================
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    // =============================================================
    // PRODUCT SERVICE
    // =============================================================
    public static class ProductService
    {
        private static DoAnLapTrinhWeb.Models.QUANLYBANTRASUAEntities db =
            new DoAnLapTrinhWeb.Models.QUANLYBANTRASUAEntities();

        public static DoAnLapTrinhWeb.Models.Product GetById(
            string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
                return null;

            string id = productId.Trim();

            return db.Products
                .Include("ProductSizes")
                .Include("ProductToppings")
                .FirstOrDefault(p =>
                    p.product_id.Trim() == id);
        }

        public static List<DoAnLapTrinhWeb.Models.Product>
            GetAvailable()
        {
            return db.Products
                .Where(p => p.status == "Available")
                .ToList();
        }
    }
}
