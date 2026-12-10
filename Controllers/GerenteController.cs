using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Tesis_Dylan.Models;
using Tesis_Dylan.Filters;

namespace Tesis_Dylan.Controllers
{
    public class GerenteController : Controller
    {
        private DB_OasisEntities db = new DB_OasisEntities();

        // GET: Gerente
        [Gerente]
        public ActionResult Gerente()
        {
            return View();
        }

        #region Alerta Insumos

        // 🔥 INSUMOS CRÍTICOS — desde 1.5 kg / 1.5 L
        public ActionResult ObtenerAlertasInsumos()
        {
            var criticos = db.EntradaInsumos
                .Where(i =>

                    // ❌ Nunca mostrar AGUA
                    i.Nombre != "AGUA" &&

                    (
                        (i.Unidad == "Gramos" && i.Cantidad <= 1500) ||
                        (i.Unidad == "Kilogramos" && i.Cantidad <= 1.5m) ||

                        (i.Unidad == "Mililitros" && i.Cantidad <= 1500) ||
                        (i.Unidad == "Litros" && i.Cantidad <= 1.5m)
                    )
                )
                .OrderBy(i => i.Cantidad)
                .Select(i => new
                {
                    Nombre = i.Nombre,
                    Cantidad = i.Cantidad,
                    Unidad = i.Unidad
                })
                .ToList();

            return Json(criticos, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult AlertaProximosAVencer()
        {
            var hoy = DateTime.Today;
            var limite = hoy.AddDays(2);

            // Filtrar en la base de datos por fecha truncada y luego proyectar/formattear en memoria
            var query = db.EntradaInsumos
                .Where(i => i.FechaVencimiento.HasValue &&
                            DbFunctions.TruncateTime(i.FechaVencimiento) >= hoy &&
                            DbFunctions.TruncateTime(i.FechaVencimiento) <= limite)
                .Select(i => new { i.Nombre, i.Cantidad, i.Unidad, i.FechaVencimiento });

            var proximosAVencer = query
                .AsEnumerable() // pasar a memoria para formateo de fecha y cálculo de días restantes
                .Select(i => new
                {
                    i.Nombre,
                    i.Cantidad,
                    i.Unidad,
                    FechaVencimiento = i.FechaVencimiento.Value.ToString("yyyy-MM-dd"),
                    DiasRestantes = (i.FechaVencimiento.Value.Date - hoy).Days
                })
                .OrderBy(x => x.DiasRestantes)
                .ToList();

            return Json(proximosAVencer, JsonRequestBehavior.AllowGet);
        }

        public JsonResult AlertaInsumosVencidos()
        {
            var hoy = DateTime.Today;

            var vencidos = db.InventarioHistorials
                .Where(i =>
                    i.NombreInsumo != "AGUA" &&                // ❌ No AGUA
                    i.FechaVencimiento.HasValue
                )
                .ToList()
                .Select(i => new
                {
                    i.NombreInsumo,
                    i.CantidadDescontada,
                    i.Unidad,
                    FechaVencimiento = i.FechaVencimiento.Value,
                    DiasVencido = (hoy - i.FechaVencimiento.Value.Date).Days
                })
                .Where(i => i.DiasVencido >= 0)
                .Select(i => new
                {
                    i.NombreInsumo,
                    i.CantidadDescontada,
                    i.Unidad,
                    FechaVencimiento = i.FechaVencimiento.ToString("yyyy-MM-dd")
                })
                .ToList();

            return Json(vencidos, JsonRequestBehavior.AllowGet);
        }


        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}