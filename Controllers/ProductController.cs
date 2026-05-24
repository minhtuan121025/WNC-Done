using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using OfficeOpenXml;
using PhoneShop.Data;
using PhoneShop.Filters;
using PhoneShop.Models;

namespace PhoneShop.Controllers
{
    [SessionAuthorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        // GET: /Product
        public ActionResult Index(int page = 1, int pageSize = 10,
                                  string search = null, int? type = null)
        {
            var data  = DatabaseHelper.GetProductsPaged(page, pageSize, search, type);
            var types = DatabaseHelper.GetAllProductTypes();
            ViewBag.ProductTypes = new SelectList(types, "ProductTypeID", "TypeName", type);
            ViewBag.CurrentType  = type;
            return View(data);
        }

        // GET: /Product/Create
        public ActionResult Create()
        {
            ViewBag.ProductTypes = new SelectList(
                DatabaseHelper.GetAllProductTypes(), "ProductTypeID", "TypeName");
            return View(new Product { CreateDate = DateTime.Now, UpdateDate = DateTime.Now });
        }

        // POST: /Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product p, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
                p.PathImage = SaveImage(imageFile);

            if (ModelState.IsValid)
            {
                DatabaseHelper.InsertProduct(p);
                TempData["Success"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.ProductTypes = new SelectList(
                DatabaseHelper.GetAllProductTypes(), "ProductTypeID", "TypeName", p.ProductType);
            return View(p);
        }

        // GET: /Product/Edit/5
        public ActionResult Edit(int id)
        {
            var product = DatabaseHelper.GetProductByID(id);
            if (product == null) return HttpNotFound();
            ViewBag.ProductTypes = new SelectList(
                DatabaseHelper.GetAllProductTypes(), "ProductTypeID", "TypeName", product.ProductType);
            return View(product);
        }

        // POST: /Product/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Product p, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                p.PathImage = SaveImage(imageFile);
            }
            else
            {
                var existing = DatabaseHelper.GetProductByID(p.ProductID);
                if (existing != null) p.PathImage = existing.PathImage;
            }

            if (ModelState.IsValid)
            {
                DatabaseHelper.UpdateProduct(p);
                TempData["Success"] = "Cập nhật thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.ProductTypes = new SelectList(
                DatabaseHelper.GetAllProductTypes(), "ProductTypeID", "TypeName", p.ProductType);
            return View(p);
        }

        // GET: /Product/Details/5
        public ActionResult Details(int id)
        {
            var product = DatabaseHelper.GetProductByID(id);
            if (product == null) return HttpNotFound();
            return View(product);
        }

        // POST: /Product/Delete  (AJAX)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try   { DatabaseHelper.DeleteProduct(id); return Json(new { success = true, message = "Xóa thành công!" }); }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // POST: /Product/DeleteMultiple  (AJAX)
        [HttpPost]
        public JsonResult DeleteMultiple(List<int> ids)
        {
            if (ids == null || ids.Count == 0)
                return Json(new { success = false, message = "Chưa chọn bản ghi nào!" });
            try
            {
                DatabaseHelper.DeleteMultipleProducts(ids);
                return Json(new { success = true, message = $"Đã xóa {ids.Count} sản phẩm!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // POST: /Product/Copy  (AJAX)
        [HttpPost]
        public JsonResult Copy(int id)
        {
            try   { var newId = DatabaseHelper.CopyProduct(id); return Json(new { success = true, newId }); }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // POST: /Product/CopyMultiple  (AJAX)
        [HttpPost]
        public JsonResult CopyMultiple(List<int> ids)
        {
            if (ids == null || ids.Count == 0)
                return Json(new { success = false, message = "Chưa chọn bản ghi nào!" });
            try
            {
                foreach (var id in ids) DatabaseHelper.CopyProduct(id);
                return Json(new { success = true, message = $"Đã sao chép {ids.Count} sản phẩm!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // GET: /Product/ExportExcel
        public ActionResult ExportExcel(string search = null, int? type = null)
        {
            var data = DatabaseHelper.GetProductsPaged(1, 10000, search, type);
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("SanPham");
                string[] headers = { "STT","Mã SP","Tên sản phẩm","Loại SP",
                                     "Số lượng","Đơn vị","Giá bán","Mô tả","Ngày tạo" };
                for (int i = 0; i < headers.Length; i++)
                {
                    ws.Cells[1, i + 1].Value = headers[i];
                    ws.Cells[1, i + 1].Style.Font.Bold = true;
                }
                int row = 2;
                foreach (var p in data.Items)
                {
                    ws.Cells[row, 1].Value = row - 1;
                    ws.Cells[row, 2].Value = p.ProductID;
                    ws.Cells[row, 3].Value = p.ProductName;
                    ws.Cells[row, 4].Value = p.TypeName;
                    ws.Cells[row, 5].Value = p.Quantity;
                    ws.Cells[row, 6].Value = p.Unit;
                    ws.Cells[row, 7].Value = (double)p.Price;
                    ws.Cells[row, 8].Value = p.Description;
                    ws.Cells[row, 9].Value = p.CreateDate.ToString("dd/MM/yyyy");
                    row++;
                }
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
                return File(pkg.GetAsByteArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "DanhSachSanPham.xlsx");
            }
        }

        // GET: /Product/ExportJson
        public ActionResult ExportJson(string search = null, int? type = null)
        {
            var data = DatabaseHelper.GetProductsPaged(1, 10000, search, type);
            var json = JsonConvert.SerializeObject(data.Items, Formatting.Indented);
            return File(Encoding.UTF8.GetBytes(json), "application/json", "SanPham.json");
        }

        // POST: /Product/ImportExcel  (AJAX)
        // FIX: bọc toàn bộ insert trong 1 transaction — lỗi giữa chừng thì rollback
        [HttpPost]
        public JsonResult ImportExcel(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
                return Json(new { success = false, message = "Vui lòng chọn file Excel!" });

            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                var types   = DatabaseHelper.GetAllProductTypes();
                var toInsert = new List<Product>();

                using (var pkg = new ExcelPackage(file.InputStream))
                {
                    var ws   = pkg.Workbook.Worksheets[0];
                    int rows = ws.Dimension?.Rows ?? 0;

                    for (int r = 2; r <= rows; r++)
                    {
                        var name = ws.Cells[r, 3].Text?.Trim();
                        if (string.IsNullOrEmpty(name)) continue;

                        int? typeId   = null;
                        var  typeName = ws.Cells[r, 4].Text?.Trim();
                        if (!string.IsNullOrEmpty(typeName))
                        {
                            var matched = types.Find(t =>
                                t.TypeName.Equals(typeName, StringComparison.OrdinalIgnoreCase));
                            if (matched != null) typeId = matched.ProductTypeID;
                        }

                        toInsert.Add(new Product
                        {
                            ProductName = name,
                            ProductType = typeId,
                            Quantity    = int.TryParse(ws.Cells[r, 5].Text, out int qty) ? qty : 0,
                            Unit        = ws.Cells[r, 6].Text?.Trim(),
                            Price       = decimal.TryParse(ws.Cells[r, 7].Text,
                                          System.Globalization.NumberStyles.Any,
                                          System.Globalization.CultureInfo.InvariantCulture,
                                          out decimal price) ? price : 0,
                            Description = ws.Cells[r, 8].Text?.Trim(),
                            CreateDate  = DateTime.Now,
                            UpdateDate  = DateTime.Now
                        });
                    }
                }

                // Insert tất cả trong 1 transaction
                DatabaseHelper.InsertProductsBulk(toInsert);
                return Json(new { success = true, message = $"Import thành công {toInsert.Count} sản phẩm!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi import: " + ex.Message });
            }
        }

        // ── Helper lưu ảnh ──────────────────────────────────────────
        private string SaveImage(HttpPostedFileBase file)
        {
            var ext      = Path.GetExtension(file.FileName).ToLower();
            var fileName = Guid.NewGuid().ToString("N") + ext;
            var dir      = Server.MapPath("~/Content/images/products");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            file.SaveAs(Path.Combine(dir, fileName));
            return "/Content/images/products/" + fileName;
        }
    }
}
