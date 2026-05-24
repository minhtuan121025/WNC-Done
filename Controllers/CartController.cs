using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using PhoneShop.Data;
using PhoneShop.Filters;
using PhoneShop.Models;

namespace PhoneShop.Controllers
{
    public class CartController : Controller
    {
        private const string CartKey = "ShoppingCart";

        private List<CartItem> GetCart()
        {
            var cart = Session[CartKey] as List<CartItem>;
            if (cart == null) { cart = new List<CartItem>(); Session[CartKey] = cart; }
            return cart;
        }

        // GET: /Cart
        public ActionResult Index() => View(GetCart());

        // POST: /Cart/Add  (AJAX)
        [HttpPost]
        public JsonResult Add(int productId, int quantity = 1)
        {
            var product = DatabaseHelper.GetProductByID(productId);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại." });
            if (product.Quantity == 0)
                return Json(new { success = false, message = "Sản phẩm đã hết hàng." });

            if (quantity < 1) quantity = 1;

            var cart     = GetCart();
            var existing = cart.FirstOrDefault(c => c.ProductID == productId);
            if (existing != null)
            {
                int newQty = existing.Quantity + quantity;
                existing.Quantity = newQty > product.Quantity ? product.Quantity : newQty;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID   = product.ProductID,
                    ProductName = product.ProductName,
                    PathImage   = product.PathImage,
                    Price       = product.Price,
                    Quantity    = quantity > product.Quantity ? product.Quantity : quantity,
                    TypeName    = product.TypeName
                });
            }

            return Json(new { success = true, message = "Đã thêm vào giỏ hàng!",
                              totalItems = cart.Sum(c => c.Quantity) });
        }

        // POST: /Cart/UpdateQuantity  (AJAX)
        [HttpPost]
        public JsonResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item == null) return Json(new { success = false });

            if (quantity <= 0)
            {
                cart.Remove(item);
            }
            else
            {
                var product = DatabaseHelper.GetProductByID(productId);
                item.Quantity = (product != null && quantity > product.Quantity)
                    ? product.Quantity : quantity;
            }

            return Json(new { success = true,
                total     = cart.Sum(c => c.SubTotal).ToString("N0"),
                itemCount = cart.Sum(c => c.Quantity) });
        }

        // POST: /Cart/Remove  (AJAX)
        [HttpPost]
        public JsonResult Remove(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null) cart.Remove(item);

            return Json(new { success = true,
                total     = cart.Sum(c => c.SubTotal).ToString("N0"),
                itemCount = cart.Sum(c => c.Quantity) });
        }

        // GET: /Cart/Count  (AJAX badge)
        public JsonResult Count() =>
            Json(GetCart().Sum(c => c.Quantity), JsonRequestBehavior.AllowGet);

        // GET: /Cart/Checkout
        [SessionAuthorize]
        public ActionResult Checkout()
        {
            var cart = GetCart();
            if (!cart.Any()) { TempData["Error"] = "Giỏ hàng trống!"; return RedirectToAction("Index"); }
            return View(cart);
        }

        // POST: /Cart/PlaceOrder
        // FIX: toàn bộ tạo đơn + chi tiết + trừ tồn kho trong 1 transaction
        [HttpPost]
        [ValidateAntiForgeryToken]
        [SessionAuthorize]
        public ActionResult PlaceOrder(string note)
        {
            var cart = GetCart();
            if (!cart.Any()) { TempData["Error"] = "Giỏ hàng trống!"; return RedirectToAction("Index"); }

            int     userId  = (int)Session["UserID"];
            decimal total   = cart.Sum(c => c.SubTotal);
            int     orderId = DatabaseHelper.CreateOrderFull(userId, total, note, cart);

            if (orderId <= 0)
            {
                TempData["Error"] = "Đặt hàng thất bại. Vui lòng thử lại!";
                return RedirectToAction("Checkout");
            }

            Session[CartKey] = null;
            return RedirectToAction("OrderSuccess", new { id = orderId });
        }

        // GET: /Cart/OrderSuccess
        public ActionResult OrderSuccess(int id)
        {
            ViewBag.OrderId = id;
            return View();
        }
    }
}
