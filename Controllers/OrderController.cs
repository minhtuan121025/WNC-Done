using System.Web.Mvc;
using PhoneShop.Data;
using PhoneShop.Filters;

namespace PhoneShop.Controllers
{
    [SessionAuthorize(Roles = "Admin")]
    public class OrderController : Controller
    {
        public ActionResult Index(string status = null)
        {
            ViewBag.Stats        = DatabaseHelper.GetOrderStats();
            ViewBag.StatusFilter = status;
            return View(DatabaseHelper.GetAllOrders(status));
        }

        public ActionResult Details(int id)
        {
            var order = DatabaseHelper.GetOrderByID(id);
            if (order == null) return HttpNotFound();
            return View(order);
        }

        [HttpPost]
        public JsonResult UpdateStatus(int id, string status) =>
            Json(new { success = DatabaseHelper.UpdateOrderStatus(id, status) });

        [HttpPost]
        public JsonResult Delete(int id) =>
            Json(new { success = DatabaseHelper.DeleteOrder(id) });
    }
}
