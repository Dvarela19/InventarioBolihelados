using System.Web;
using System.Web.Mvc;

namespace Tesis_Dylan
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            // Descomenta la siguiente línea al desplegar en producción con HTTPS
            // filters.Add(new RequireHttpsAttribute());
        }
    }
}
