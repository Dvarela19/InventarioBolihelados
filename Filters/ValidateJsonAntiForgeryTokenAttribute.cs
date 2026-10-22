using System;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;

namespace Tesis_Dylan.Filters
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class ValidateJsonAntiForgeryTokenAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            var request = filterContext.HttpContext.Request;

            // Lee el token del header (enviado por el JS) y del cookie (establecido por @Html.AntiForgeryToken)
            var cookieToken = request.Cookies["__RequestVerificationToken"]?.Value;
            var headerToken = request.Headers["X-RequestVerificationToken"];

            try
            {
                AntiForgery.Validate(cookieToken, headerToken);
            }
            catch (HttpAntiForgeryException)
            {
                filterContext.Result = new HttpStatusCodeResult(403, "Token CSRF inválido o ausente.");
            }
        }
    }
}
