using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Timers;
using System.Web.Mvc;
using Tesis_Dylan.Models;

namespace Tesis_Dylan.Controllers
{
    public class CrearProductoController : Controller
    {
        private DB_OasisEntities db = new DB_OasisEntities();
        // GET: CrearProducto
        public ActionResult Index()
        {
            return View();
        }

        #region Crear Producto
        [HttpPost]
        public ActionResult RegistrarProduccion(string sabor, string descripcion, int cantidadProducida)
        {
            using (var db = new DB_OasisEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                // 0️⃣ Revisar vencidos antes de usar insumos
                var marcadosAntes = RevisarVencidosYAgotados(db);

                var formula = db.Recetas.FirstOrDefault(f => f.ProductoNombre == sabor);
                if (formula == null)
                    return Json(new { success = false, message = $"No existe fórmula para el sabor {sabor}." });

                // 1️⃣ Crear o actualizar producto
                var producto = db.Productoes.FirstOrDefault(p => p.Nombre == sabor);
                if (producto != null)
                {
                    producto.StockActual += cantidadProducida;
                    if (!string.IsNullOrEmpty(descripcion))
                        producto.Descripcion = descripcion;
                    producto.EstadoProducto = true;
                    db.Entry(producto).State = EntityState.Modified;
                }
                else
                {
                    producto = new Producto
                    {
                        Nombre = sabor,
                        Descripcion = descripcion ?? "",
                        StockActual = cantidadProducida,
                        EstadoProducto = true
                    };
                    db.Productoes.Add(producto);
                }

                // 2️⃣ Insumos requeridos (base)
                var insumosRequeridosBase = new Dictionary<string, decimal>
        {
            { "SABORIZANTE", Convert.ToDecimal(formula.Saborizante) * cantidadProducida },
            { "AZUCAR",      Convert.ToDecimal(formula.Azucar)     * cantidadProducida },
            { "AGUA",        Convert.ToDecimal(formula.Agua)       * cantidadProducida },
            { "LECHE_POLVO", Convert.ToDecimal(formula.LechePolvo) * cantidadProducida },
            { "EMPAQUE",     Convert.ToDecimal(formula.Empaque)    * cantidadProducida }
        };

                // 3️⃣ Validar disponibilidad
                foreach (var kv in insumosRequeridosBase)
                {
                    var lotes = db.EntradaInsumos
                        .Where(i => i.Nombre == kv.Key && (i.Cantidad ?? 0m) > 0)
                        .OrderBy(i => i.FechaIngreso)
                        .ToList();

                    decimal disponible = lotes.Sum(l => ToBase(l.Cantidad ?? 0m, l.Unidad).cantidadBase);

                    if (disponible < kv.Value)
                        return Json(new
                        {
                            success = false,
                            message = $"No hay suficiente {kv.Key}. Necesario: {kv.Value}, Disponible: {disponible}"
                        });
                }

                // 4️⃣ Descuento FIFO + historial
                foreach (var kv in insumosRequeridosBase)
                {
                    decimal restanteBase = kv.Value;

                    var lotes = db.EntradaInsumos
                        .Where(i => i.Nombre == kv.Key && (i.Cantidad ?? 0m) > 0)
                        .OrderBy(i => i.FechaIngreso)
                        .ToList();

                    foreach (var lote in lotes)
                    {
                        if (restanteBase <= 0) break;

                        var baseInfo = ToBase(lote.Cantidad ?? 0m, lote.Unidad);
                        if (baseInfo.cantidadBase <= 0) continue;

                        decimal descontarBase = Math.Min(baseInfo.cantidadBase, restanteBase);
                        decimal descontarUnidad = FromBase(descontarBase, lote.Unidad);

                        lote.Cantidad -= descontarUnidad;
                        if (lote.Cantidad < 0) lote.Cantidad = 0;

                        restanteBase -= descontarBase;

                        var historial = new InventarioHistorial
                        {
                            NombreInsumo = kv.Key,
                            CantidadDescontada = Convert.ToInt32(Math.Round(descontarUnidad)),
                            Unidad = lote.Unidad,
                            FechaIngreso = lote.FechaIngreso,
                            FechaDescuento = DateTime.Now,
                            FechaVencimiento = lote.FechaVencimiento,
                            FechaAgotado = (lote.Cantidad == 0m) ? DateTime.Now : (DateTime?)null
                        };

                        db.InventarioHistorials.Add(historial);
                        db.Entry(lote).State = EntityState.Modified;
                    }
                }

                // 5️⃣ Guardar todo lo anterior
                db.SaveChanges();

                // 6️⃣ 🔥 INVENTARIO DE PAQUETES (1 paquete = 30 bolis)
                producto = db.Productoes.FirstOrDefault(p => p.Nombre == sabor);
                if (producto != null)
                {
                    int paquetes = producto.StockActual / 30;

                    var inventarioPaquete = db.InventarioPaquetes.FirstOrDefault(i => i.Sabor == sabor);
                    if (inventarioPaquete != null)
                    {
                        inventarioPaquete.Paquetes = paquetes;
                        db.Entry(inventarioPaquete).State = EntityState.Modified;
                    }
                    else if (paquetes > 0)
                    {
                        db.InventarioPaquetes.Add(new InventarioPaquete
                        {
                            Sabor = sabor,
                            Paquetes = paquetes
                        });
                    }

                    db.SaveChanges();
                }

                // 7️⃣ Revisión final de vencidos
                var insumosMarcados = RevisarVencidosYAgotados(db);

                transaction.Commit();

                return Json(new
                {
                    success = true,
                    message = $"Producción de {cantidadProducida} bolihelados sabor {sabor} registrada."
                });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    System.Diagnostics.Trace.TraceError("RegistrarProduccion error: " + ex);
                    return Json(new { success = false, message = "Error al registrar la producción. Intenta de nuevo." });
                }
            }
        }
        #endregion

        #region Helpers de unidad y revisión

        // Convierte cantidad en su unidad a unidad base (Gramos o Mililitros)
        private (decimal cantidadBase, string unidadBase) ToBase(decimal cantidad, string unidad)
        {
            if (string.IsNullOrWhiteSpace(unidad)) return (cantidad, unidad);

            var u = unidad.Trim().ToLowerInvariant();
            switch (u)
            {
                case "kilogramos":
                case "kg":
                    return (cantidad * 1000m, "Gramos");
                case "gramos":
                case "g":
                    return (cantidad, "Gramos");
                case "miligramos":
                case "mg":
                    return (cantidad / 1000m, "Gramos");
                case "litros":
                case "l":
                    return (cantidad * 1000m, "Mililitros");
                case "mililitros":
                case "ml":
                    return (cantidad, "Mililitros");
                case "unidad":
                case "unidades":
                case "pieza":
                case "piezas":
                case "ud":
                case "uds":
                    return (cantidad, "Unidades");
                default:
                    return (cantidad, unidad);
            }
        }
        // Convierte desde base (g o ml) a la unidad destino
        private decimal FromBase(decimal cantidadBase, string unidadDestino)
        {
            if (string.IsNullOrWhiteSpace(unidadDestino)) return cantidadBase;

            var u = unidadDestino.Trim().ToLowerInvariant();
            switch (u)
            {
                case "kilogramos":
                case "kg":
                    return cantidadBase / 1000m;
                case "gramos":
                case "g":
                    return cantidadBase;
                case "miligramos":
                case "mg":
                    return cantidadBase * 1000m;
                case "litros":
                case "l":
                    return cantidadBase / 1000m;
                case "mililitros":
                case "ml":
                    return cantidadBase;
                case "unidad":
                case "unidades":
                case "pieza":
                case "piezas":
                case "ud":
                case "uds":
                    return cantidadBase;
                default:
                    return cantidadBase;
            }
        }
        // Si tu columna de historial fuera decimal, puedes devolver decimal; ahora redondea para int?.
        private decimal ConvertToDecimalCompatible(decimal value)
        {
            return value;
        }

        // Revisar vencidos y marcarlos en historial; devuelve lista de nombres marcados (texto)
        private List<string> RevisarVencidosYAgotados(DB_OasisEntities db)
        {
            var hoy = DateTime.Today;

            // Tomamos lotes que tienen cantidad > 0 y fecha de vencimiento anterior a hoy
            var insumosVencidos = db.EntradaInsumos
                .Where(i => (i.Cantidad ?? 0m) > 0 && i.FechaVencimiento.HasValue && DbFunctions.TruncateTime(i.FechaVencimiento) < hoy)
                .ToList();

            var insumosMarcados = new List<string>();

            foreach (var insumo in insumosVencidos)
            {
                // Evitar duplicados: buscamos si ya existe historial para ese lote (por FechaIngreso y Nombre)
                bool yaMarcado = db.InventarioHistorials.Any(h =>
                    h.NombreInsumo == insumo.Nombre &&
                    h.FechaIngreso == insumo.FechaIngreso &&
                    h.FechaVencimiento != null);

                if (!yaMarcado)
                {
                    var cantidadEnEntero = insumo.Cantidad.HasValue ? Convert.ToInt32(Math.Round(insumo.Cantidad.Value)) : (int?)null;

                    var historial = new InventarioHistorial
                    {
                        NombreInsumo = insumo.Nombre,
                        CantidadDescontada = cantidadEnEntero,
                        Unidad = insumo.Unidad,
                        FechaIngreso = insumo.FechaIngreso,
                        FechaDescuento = DateTime.Now,
                        FechaVencimiento = insumo.FechaVencimiento,
                        FechaAgotado = null
                    };

                    db.InventarioHistorials.Add(historial);

                    // marcar como consumido
                    insumo.Cantidad = 0m;

                    var fechaIngresoTexto = insumo.FechaIngreso.HasValue
                        ? insumo.FechaIngreso.Value.ToShortDateString()
                        : "Sin fecha";

                    insumosMarcados.Add($"{insumo.Nombre} (Ingreso: {fechaIngresoTexto})");
                }
            }

            db.SaveChanges();

            return insumosMarcados;
        }

        #endregion

        #region Obtener bolsa de bolis 

        [HttpPost]
        public ActionResult GuardarEntrega(int idPedido)
        {
            using (var db = new DB_OasisEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                var pedido = db.Pedidoes.FirstOrDefault(p => p.IdPedido == idPedido);
                if (pedido == null)
                    return Json(new { success = false, message = "Pedido no encontrado." });

                var sabor = pedido.NombreProducto;
                int paquetes = pedido.Cantidad ?? 0;

                var inventario = db.InventarioPaquetes.FirstOrDefault(i => i.Sabor == sabor);
                var producto = db.Productoes.FirstOrDefault(p => p.Nombre == sabor);

                if (inventario == null || (inventario.Paquetes ?? 0) < paquetes)
                    return Json(new { success = false, message = $"No hay suficientes paquetes de {sabor} en inventario." });

                if (producto == null || producto.StockActual < paquetes * 30)
                    return Json(new { success = false, message = $"No hay suficiente stock de {sabor}." });

                // Guardar en Entregas (como historial)
                var entrega = new Entrega
                {
                    ClienteID = pedido.ClienteID,
                    NombreCliente = pedido.NombreCliente,
                    Paquete = paquetes,
                    Sabor = sabor,
                    Fecha = DateTime.Today,
                    Hora = DateTime.Now.TimeOfDay,
                    EstadoCliente = "Completado"
                };
                db.Entregas.Add(entrega);

                // Descontar del inventario de paquetes y producto
                inventario.Paquetes = (inventario.Paquetes ?? 0) - paquetes;
                producto.StockActual -= paquetes * 30;

                db.Entry(inventario).State = EntityState.Modified;
                db.Entry(producto).State = EntityState.Modified;

                // Cambiar estados
                pedido.Estado = "Completado";
                var cliente = db.Clientes.FirstOrDefault(c => c.ClienteID == pedido.ClienteID);
                if (cliente != null)
                {
                    cliente.Estado = "Neutro";
                    db.Entry(cliente).State = EntityState.Modified;
                }

                db.SaveChanges();
                transaction.Commit();

                return Json(new { success = true, message = "Entrega registrada, stock actualizado y cliente marcado como neutro." });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    System.Diagnostics.Trace.TraceError("GuardarEntrega error: " + ex);
                    return Json(new { success = false, message = "Error al registrar la entrega. Intenta de nuevo." });
                }
            }
        }
        [HttpGet]
        public JsonResult ObtenerEntregasPorDia(DateTime fecha)
        {
            var entregas = db.Entregas
                .Where(e => DbFunctions.TruncateTime(e.Fecha) == fecha.Date)
                .Select(e => new
                {
                    Sabor = e.Sabor,
                    Paquete = e.Paquete,
                    Fecha = e.Fecha,
                    Hora = e.Hora
                })
                .ToList();

            return Json(entregas, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult ObtenerPaquetesListos()
        {
            using (var db = new DB_OasisEntities())
            {
                var resultados = db.Productoes
                    .GroupBy(p => p.Nombre)
                    .Select(g => new
                    {
                        Sabor = g.Key,
                        CantidadTotal = g.Sum(x => x.StockActual),
                        Paquetes = g.Sum(x => x.StockActual) / 30
                    })
                    .Where(r => r.Paquetes >= 1)
                    .ToList();

                foreach (var item in resultados)
                {
                    var inventarioExistente = db.InventarioPaquetes.FirstOrDefault(i => i.Sabor == item.Sabor);

                    if (inventarioExistente != null)
                    {
                        // Actualizar registro existente
                        inventarioExistente.Paquetes = item.Paquetes;
                        db.Entry(inventarioExistente).State = EntityState.Modified;
                    }
                    else
                    {
                        // Insertar nuevo registro
                        var inventario = new InventarioPaquete
                        {
                            Sabor = item.Sabor,
                            Paquetes = item.Paquetes
                        };
                        db.InventarioPaquetes.Add(inventario);
                    }
                }
                db.SaveChanges();

                return Json(new { success = true, message = "Datos guardados/actualizados en InventarioPaquetes." });
            }
        }

        [HttpGet]
        public JsonResult ObtenerCantidadPaquetes(string sabor)
        {
            // Primero, intentamos leer el inventario de paquetes existente
            var inventario = db.InventarioPaquetes.FirstOrDefault(ip => ip.Sabor == sabor);
            if (inventario != null)
            {
                return Json(new { cantidad = inventario.Paquetes ?? 0 }, JsonRequestBehavior.AllowGet);
            }

            // Si no existe registro en InventarioPaquetes, calculamos paquetes a partir del StockActual
            var producto = db.Productoes.FirstOrDefault(p => p.Nombre == sabor);
            if (producto != null)
            {
                int paquetes = producto.StockActual / 30; // división entera: 30 bolis = 1 paquete
                return Json(new { cantidad = paquetes }, JsonRequestBehavior.AllowGet);
            }

            // Si no existe producto, devolvemos 0
            return Json(new { cantidad = 0 }, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult ObtenerClientesPendientes()
        {
            using (var db = new DB_OasisEntities())
            {
                var pendientes = db.Pedidoes
                    .Where(p => p.Estado == "Pendiente")
                    .Select(p => new
                    {
                        p.IdPedido,
                        p.ClienteID,
                        p.NombreCliente,
                        p.NombreProducto,
                        p.Cantidad
                    })
                    .ToList();

                return Json(pendientes, JsonRequestBehavior.AllowGet);
            }
        }

        #endregion
    }
}