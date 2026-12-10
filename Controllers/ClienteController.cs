using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Tesis_Dylan.Models;
using Tesis_Dylan.Filters;

namespace Tesis_Dylan.Controllers
{
    public class ClienteController : Controller
    {
        // GET: Cliente
        private DB_OasisEntities db = new DB_OasisEntities();

        public ActionResult Index()
        {
            var clientes = db.Clientes.ToList();
            return View(clientes);
        }
        [Gerente]
        public ActionResult Cliente()
        {
            return View();
        }
        public ActionResult ClienteEmpleado()
        {
            return View();
        }
        [Gerente]
        public ActionResult NuevoPedido()
        {
            return View();
        }
        public ActionResult NuevoPedidoEmpleado()
        {
            return View();
        }
        [HttpPost]
        public JsonResult AgregarCliente(string nombre, string telefono, string provincia)
        {
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100)
                return Json(new { success = false, message = "Nombre inválido (máx. 100 caracteres)." });

            if (string.IsNullOrWhiteSpace(telefono) || telefono.Length > 20 ||
                !System.Text.RegularExpressions.Regex.IsMatch(telefono, @"^[\d\+\-\s\(\)]+$"))
                return Json(new { success = false, message = "Teléfono inválido (solo dígitos, +, -, espacios)." });

            if (string.IsNullOrWhiteSpace(provincia) || provincia.Length > 100)
                return Json(new { success = false, message = "Provincia inválida (máx. 100 caracteres)." });

            if (db.Clientes.Any(c => c.Telefono == telefono.Trim()))
                return Json(new { success = false, message = "Ya existe un cliente registrado con ese número de teléfono." });

            var nuevo = new Cliente
            {
                Nombre = nombre.Trim(),
                Telefono = telefono.Trim(),
                Provincia = provincia.Trim(),
                Estado = "Neutro"
            };

            db.Clientes.Add(nuevo);
            db.SaveChanges();

            return Json(new { success = true, message = "Cliente agregado correctamente." });
        }
        public JsonResult ObtenerClientes()
        {
            var clientes = db.Clientes.Select(c => new
            {
                c.Nombre,
                c.Telefono,
                c.Provincia,
                c.Estado
            }).ToList();

            return Json(clientes, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult ObtenerClientesPedido()
        {
            // Antes: .Where(c => c.Estado == "Neutro")
            var clientes = db.Clientes
                .Select(c => new
                {
                    c.ClienteID,
                    c.Nombre
                    // opcional: c.Estado
                })
                .ToList();

            return Json(clientes, JsonRequestBehavior.AllowGet);
        }
        public JsonResult ObtenerProvincias()
        {
            var provincias = db.Provincias.Select(p => new
            {
                p.ID_Provincia,
                Provincia = p.Provincia1 
            }).ToList();

            return Json(provincias, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult ObtenerSabores()
        {
            var sabores = db.Sabores
                .OrderBy(s => s.Nombre)
                .Select(s => new
                {
                    s.SaborID,
                    s.Nombre
                })
                .ToList();

            return Json(sabores, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult GuardarPedidoMultiple(int clienteID, List<Pedido> productos)
        {
            try
            {
                using (var db = new DB_OasisEntities())
                {
                    // Verificamos que el cliente exista
                    var cliente = db.Clientes.FirstOrDefault(c => c.ClienteID == clienteID);
                    if (cliente == null)
                        return Json(new { success = false, message = "Cliente no encontrado." });

                    foreach (var item in productos)
                    {
                        // Validar si el sabor existe en la tabla Sabores
                        var sabor = db.Sabores.FirstOrDefault(s => s.Nombre == item.NombreProducto);
                        if (sabor == null)
                            return Json(new { success = false, message = $"Producto {item.NombreProducto} no encontrado." });

                        // Crear el nuevo pedido
                        Pedido nuevo = new Pedido
                        {
                            ClienteID = cliente.ClienteID,
                            NombreCliente = cliente.Nombre,
                            NombreProducto = item.NombreProducto,
                            Cantidad = item.Cantidad,
                            Fecha = DateTime.Now,
                            Estado = "Pendiente"
                        };

                        db.Pedidoes.Add(nuevo);
                    }

                    // Actualizar estado del cliente a "Pendiente"
                    cliente.Estado = "Pendiente";
                    db.Entry(cliente).State = System.Data.Entity.EntityState.Modified;

                    db.SaveChanges();

                    return Json(new { success = true, message = "Pedido registrado correctamente." });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("GuardarPedidoMultiple error: " + ex);
                return Json(new { success = false, message = "Error al guardar el pedido. Intenta de nuevo." });
            }
        }

        [HttpGet]
        public JsonResult ObtenerPedidos()
        {
            var pedidos = db.Pedidoes
                .OrderByDescending(p => p.Fecha)
                .Select(p => new
                {
                    p.NombreCliente,
                    p.NombreProducto,
                    p.Cantidad,
                    p.Fecha,
                    p.Estado
                })
                .ToList();

            return Json(pedidos, JsonRequestBehavior.AllowGet);
        }

    }
}
