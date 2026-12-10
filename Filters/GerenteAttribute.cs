using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Tesis_Dylan.Models;

namespace Tesis_Dylan.Filters
{
    /// <summary>
    /// Permite el acceso solo a usuarios con sesión iniciada, activos y con rol de gerente (Rol = true).
    /// Si la sesión de ASP.NET expiró pero la cookie de inicio de sesión sigue válida,
    /// vuelve a leer el rol desde la base de datos.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class GerenteAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (!base.AuthorizeCore(httpContext))
                return false;

            var session = httpContext.Session;
            var rol = session?["Rol"] as bool?;

            if (rol == null)
            {
                var nombreUsuario = httpContext.User.Identity.Name;
                using (var db = new DB_OasisEntities())
                {
                    var usuario = db.Usuarios.FirstOrDefault(u => u.Usuario1 == nombreUsuario && u.Estado == true);
                    if (usuario == null)
                        return false;

                    rol = usuario.Rol;
                    if (session != null)
                    {
                        session["Rol"] = usuario.Rol;
                        session["Nombre"] = usuario.Nombre;
                    }
                }
            }

            return rol == true;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var httpContext = filterContext.HttpContext;

            // Sin sesión: comportamiento normal (redirige al inicio de sesión)
            if (!httpContext.User.Identity.IsAuthenticated)
            {
                base.HandleUnauthorizedRequest(filterContext);
                return;
            }

            // Con sesión pero sin rol de gerente
            if (httpContext.Request.IsAjaxRequest())
            {
                filterContext.Result = new HttpStatusCodeResult(403, "Solo el gerente puede realizar esta acción.");
            }
            else
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Empleado", action = "Empleado" }));
            }
        }
    }
}
