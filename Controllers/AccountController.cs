using System.Web.Mvc;
using PhoneShop.Data;
using PhoneShop.Models;

namespace PhoneShop.Controllers
{
    public class AccountController : Controller
    {
        // GET: /Account/Login
        public ActionResult Login()
        {
            if (Session["Username"] != null) return RedirectToAction("Index", "Home");
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid) return View(model);

            var user = DatabaseHelper.GetUserByCredentials(
                model.Username, HashHelper.SHA256(model.Password));

            if (user == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng!");
                return View(model);
            }

            Session["UserID"]   = user.UserID;
            Session["Username"] = user.Username;
            Session["FullName"] = user.FullName;
            Session["Role"]     = user.Role;

            if (user.Role == "Admin") return RedirectToAction("Index", "Product");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        public ActionResult Register()
        {
            if (Session["Username"] != null) return RedirectToAction("Index", "Home");
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (DatabaseHelper.UsernameExists(model.Username))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại!");
                return View(model);
            }

            DatabaseHelper.RegisterUser(new User
            {
                Username = model.Username,
                Password = HashHelper.SHA256(model.Password),
                FullName = model.FullName,
                Email    = model.Email,
                Phone    = model.Phone
            });

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        // GET: /Account/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
