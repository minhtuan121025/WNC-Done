using System.Web.Mvc;
using PhoneShop.Data;
using PhoneShop.Filters;

namespace PhoneShop.Controllers
{
    [SessionAuthorize]
    public class MyOrderController : Controller
    {
        public ActionResult Index()
        {
            int uid = (int)Session["UserID"];
            return View(DatabaseHelper.GetOrdersByUser(uid));
        }

        public ActionResult Details(int id)
        {
            int uid   = (int)Session["UserID"];
            var order = DatabaseHelper.GetOrderByID(id);
            if (order == null || order.UserID != uid) return HttpNotFound();
            return View(order);
        }
    }
}
