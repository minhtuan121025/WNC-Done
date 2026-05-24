using System.Web.Mvc;
using PhoneShop.Data;

namespace PhoneShop.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index(int page = 1, string search = null, int? type = null)
        {
            var data  = DatabaseHelper.GetProductsPaged(page, 12, search, type);
            ViewBag.ProductTypes = DatabaseHelper.GetAllProductTypes();
            ViewBag.CurrentType  = type;
            return View(data);
        }

        public ActionResult ProductDetail(int id)
        {
            var product = DatabaseHelper.GetProductByID(id);
            if (product == null) return HttpNotFound();
            return View(product);
        }
    }
}
