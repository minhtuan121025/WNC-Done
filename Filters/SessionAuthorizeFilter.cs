using System;
using System.Web.Mvc;

namespace PhoneShop.Filters
{
    /// <summary>
    /// Kiểm tra đăng nhập qua Session.
    /// [SessionAuthorize]              — chỉ cần đăng nhập
    /// [SessionAuthorize(Roles="Admin")] — phải có role Admin
    /// </summary>
    public class SessionAuthorizeAttribute : ActionFilterAttribute
    {
        public string Roles { get; set; }

        public override void OnActionExecuting(ActionExecutingContext ctx)
        {
            var session  = ctx.HttpContext.Session;
            var username = session?["Username"] as string;

            if (string.IsNullOrEmpty(username))
            {
                var returnUrl = Uri.EscapeDataString(ctx.HttpContext.Request.RawUrl);
                ctx.Result = new RedirectResult($"/Account/Login?returnUrl={returnUrl}");
                return;
            }

            if (!string.IsNullOrEmpty(Roles))
            {
                var userRole = session["Role"] as string ?? "";
                bool ok = false;
                foreach (var r in Roles.Split(','))
                    if (userRole.Trim().Equals(r.Trim(), StringComparison.OrdinalIgnoreCase))
                    { ok = true; break; }

                if (!ok) { ctx.Result = new HttpStatusCodeResult(403, "Forbidden"); return; }
            }

            base.OnActionExecuting(ctx);
        }
    }
}
