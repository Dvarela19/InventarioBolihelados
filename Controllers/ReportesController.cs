using Tesis_Dylan.Helpers;
using iTextSharp.text;
using iTextSharp.text.pdf;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Tesis_Dylan.Models;
using ClosedXML.Excel;
using Tesis_Dylan.Filters;

namespace Tesis_Dylan.Controllers
{
    public class ReportesController : Controller
    {
        private DB_OasisEntities db = new DB_OasisEntities();

        // GET: Reportes
        [Gerente]
        public ActionResult HistorialInventario()
        {
            return View();
        }

        [Gerente]
        public ActionResult InventarioPaquetes()
        {
            return View();
        }

        [Gerente]
        public ActionResult HistorialInsumos()
        {
            return View();
        }

        [Gerente]
        public ActionResult Usuario()
        {
            return View();
        }

        public ActionResult InventarioEmpleado()
        {
            return View();
        }

        public ActionResult PaquetesEmpleado()
        {
            return View();
        }

        public ActionResult InsumosEmpleado()
        {
            return View();
        }

        #region Historial de Inventario

        public JsonResult ObtenerInventario(DateTime? fechaInicio, DateTime? fechaFin, string nombreProducto = "")
        {
            var query = db.InventarioHistorials.AsQueryable();

            if (!string.IsNullOrEmpty(nombreProducto))
                query = query.Where(x => x.NombreInsumo == nombreProducto);

            if (fechaInicio.HasValue)
                query = query.Where(x => x.FechaIngreso >= fechaInicio.Value);

            if (fechaFin.HasValue)
                query = query.Where(x => x.FechaIngreso <= fechaFin.Value);

            var dataRaw = query
                .OrderByDescending(x => x.FechaIngreso)
                .Select(x => new
                {
                    x.NombreInsumo,
                    x.CantidadDescontada,
                    x.Unidad,
                    x.FechaIngreso,
                    x.FechaDescuento,
                    x.FechaVencimiento,
                    x.FechaAgotado
                })
                .ToList();

            // Devolvemos strings con fecha y hora (si existen) en formato "yyyy-MM-dd HH:mm:ss"
            var data = dataRaw.Select(x => new
            {
                x.NombreInsumo,
                x.CantidadDescontada,
                x.Unidad,
                FechaIngreso = x.FechaIngreso.HasValue ? x.FechaIngreso.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                FechaDescuento = x.FechaDescuento.HasValue ? x.FechaDescuento.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                FechaVencimiento = x.FechaVencimiento.HasValue ? x.FechaVencimiento.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                FechaAgotado = x.FechaAgotado.HasValue ? x.FechaAgotado.Value.ToString("yyyy-MM-dd HH:mm:ss") : ""
            }).ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public FileResult DescargarExcelFiltrado(List<List<string>> filas)
        {
            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Historial Insumo");

                string[] headers = { "Nombre Insumo", "Cantidad", "Unidad", "Fecha Ingreso", "Fecha Descuento", "Fecha Vencimiento", "Fecha Agotado" };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cell(1, i + 1).Value = headers[i];

                int row = 2;
                foreach (var fila in filas)
                {
                    for (int col = 0; col < fila.Count; col++)
                        ws.Cell(row, col + 1).Value = fila[col];
                    row++;
                }

                var rng = ws.Range(1, 1, row - 1, headers.Length);
                var table = rng.CreateTable();
                table.Theme = XLTableTheme.TableStyleMedium9;
                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Historial_Insumos_{DateTime.Now:dd-MM-yyyy}.xlsx");
                }
            }
        }

        [HttpPost]
        public FileResult DescargarPDFFiltrado(List<List<string>> filas)
        {
            using (var ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4.Rotate());
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var fontTitle = FontFactory.GetFont("Arial", 16, Font.BOLD);
                var fontHeader = FontFactory.GetFont("Arial", 12, Font.BOLD);
                var fontRow = FontFactory.GetFont("Arial", 10);

                doc.Add(new Paragraph("Historial Insumos", fontTitle));
                doc.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(7) { WidthPercentage = 100 };

                string[] headers = { "Nombre Insumo", "Cantidad", "Unidad", "Fecha Ingreso", "Fecha Descuento", "Fecha Vencimiento", "Fecha Agotado" };
                foreach (var h in headers)
                {
                    var cell = new PdfPCell(new Phrase(h, fontHeader)) { BackgroundColor = BaseColor.LIGHT_GRAY };
                    table.AddCell(cell);
                }

                foreach (var fila in filas)
                    foreach (var celda in fila)
                        table.AddCell(new Phrase(celda, fontRow));

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Historial_Insumos_{DateTime.Now:dd-MM-yyyy}.pdf");
            }
        }

        public JsonResult ObtenerProductos()
        {
            using (var dbLocal = new DB_OasisEntities())
            {
                var productos = dbLocal.Productoes
                    .Select(p => new
                    {
                        p.ProductoID,
                        p.Nombre,
                        p.Descripcion,
                        p.StockActual
                    })
                    .ToList();

                return Json(productos, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public FileResult DescargarProductosExcel(List<List<string>> filas)
        {
            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Productos Filtrados");
                string[] headers = { "Nombre", "Descripción", "Stock Actual" };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cell(1, i + 1).Value = headers[i];

                int row = 2;
                foreach (var fila in filas)
                {
                    for (int col = 0; col < fila.Count; col++)
                        ws.Cell(row, col + 1).Value = fila[col];
                    row++;
                }

                var rng = ws.Range(1, 1, row - 1, headers.Length);
                var table = rng.CreateTable();
                table.Theme = XLTableTheme.TableStyleMedium11;
                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Catalogo_Productos_{DateTime.Now:dd-MM-yyyy}.xlsx");
                }
            }
        }

        [HttpPost]
        public FileResult DescargarProductosPDF(List<List<string>> filas)
        {
            using (var ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4.Rotate(), 20, 20, 25, 20);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var fontTitle = FontFactory.GetFont("Arial", 16, Font.BOLD);
                var fontHeader = FontFactory.GetFont("Arial", 12, Font.BOLD);
                var fontRow = FontFactory.GetFont("Arial", 10);

                doc.Add(new Paragraph("Catálogo de Productos (Filtrado)", fontTitle));
                doc.Add(new Paragraph(" "));
                PdfPTable table = new PdfPTable(3) { WidthPercentage = 100 };

                string[] headers = { "Nombre", "Descripción", "Stock Actual" };
                foreach (var h in headers)
                {
                    var cell = new PdfPCell(new Phrase(h, fontHeader))
                    {
                        BackgroundColor = BaseColor.LIGHT_GRAY,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 5
                    };
                    table.AddCell(cell);
                }

                foreach (var fila in filas)
                {
                    foreach (var celda in fila)
                    {
                        table.AddCell(new PdfPCell(new Phrase(celda, fontRow)) { Padding = 4 });
                    }
                }

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Catalogo_Productos_{DateTime.Now:dd-MM-yyyy}.pdf");
            }
        }

        #endregion

        #region Inventario Paquetes

        [HttpGet]
        public JsonResult ObtenerInventarioPaquetes()
        {
            var data = db.InventarioPaquetes
                .Select(p => new { p.Sabor, p.Paquetes })
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult ObtenerEntregas()
        {
            var data = db.Entregas
                .Select(e => new { e.NombreCliente, e.Paquete, e.Sabor, e.Fecha, e.Hora, e.EstadoCliente })
                .ToList()
                .Select(e => new
                {
                    e.NombreCliente,
                    e.EstadoCliente,
                    e.Paquete,
                    e.Sabor,
                    Fecha = e.Fecha.HasValue ? e.Fecha.Value.ToString("yyyy-MM-dd") : "",
                    Hora = e.Hora.HasValue ? e.Hora.Value.ToString(@"hh\:mm") : ""
                })
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult DescargarInventarioPaquetesExcelFiltrado(List<List<string>> filas)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Inventario Paquetes");
                string[] headers = { "Sabor", "Paquetes" };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cell(1, i + 1).Value = headers[i];

                int row = 2;
                foreach (var f in filas)
                {
                    for (int col = 0; col < f.Count; col++)
                        ws.Cell(row, col + 1).Value = f[col];
                    row++;
                }

                ws.Columns().AdjustToContents();

                using (var ms = new MemoryStream())
                {
                    wb.SaveAs(ms);
                    return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Inventario_Paquetes_{DateTime.Now:dd-MM-yyyy}.xlsx");
                }
            }
        }

        [HttpPost]
        public ActionResult DescargarInventarioPaquetesPDFFiltrado(List<List<string>> filas)
        {
            using (var ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var fontTitle = FontFactory.GetFont("Arial", 16, Font.BOLD);
                var fontHeader = FontFactory.GetFont("Arial", 12, Font.BOLD);
                var fontRow = FontFactory.GetFont("Arial", 10);

                doc.Add(new Paragraph("Inventario de Paquetes", fontTitle));
                doc.Add(new Paragraph("Fecha : " + DateTime.Now.ToString("dd/MM/yyyy")));
                doc.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(2) { WidthPercentage = 100 };
                string[] headers = { "Sabor", "Paquetes" };

                foreach (var h in headers)
                {
                    var c = new PdfPCell(new Phrase(h, fontHeader)) { BackgroundColor = BaseColor.LIGHT_GRAY };
                    table.AddCell(c);
                }

                foreach (var f in filas)
                    foreach (var col in f)
                        table.AddCell(new Phrase(col, fontRow));

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Inventario_Paquetes_{DateTime.Now:dd-MM-yyyy}.pdf");
            }
        }

        [HttpPost]
        public ActionResult DescargarHistorialEntregasExcelFiltrado(List<List<string>> filas)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Historial Entregas");
                string[] headers = { "Cliente", "Paquete", "Sabor", "Fecha", "Hora", "Estado" };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cell(1, i + 1).Value = headers[i];

                int row = 2;
                foreach (var f in filas)
                {
                    for (int col = 0; col < f.Count; col++)
                        ws.Cell(row, col + 1).Value = f[col];
                    row++;
                }

                ws.Columns().AdjustToContents();

                using (var ms = new MemoryStream())
                {
                    wb.SaveAs(ms);
                    return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Historial_Entregas_{DateTime.Now:dd-MM-yyyy}.xlsx");
                }
            }
        }

        [HttpPost]
        public ActionResult DescargarHistorialEntregasPDFFiltrado(List<List<string>> filas)
        {
            using (var ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4.Rotate());
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var fontTitle = FontFactory.GetFont("Arial", 16, Font.BOLD);
                var fontHeader = FontFactory.GetFont("Arial", 12, Font.BOLD);
                var fontRow = FontFactory.GetFont("Arial", 10);

                doc.Add(new Paragraph("Historial de Entregas", fontTitle));
                doc.Add(new Paragraph("Fecha : " + DateTime.Now.ToString("dd/MM/yyyy")));
                doc.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(6) { WidthPercentage = 100 };
                string[] headers = { "Cliente", "Paquete", "Sabor", "Fecha", "Hora", "Estado" };

                foreach (var h in headers)
                {
                    var c = new PdfPCell(new Phrase(h, fontHeader)) { BackgroundColor = BaseColor.LIGHT_GRAY };
                    table.AddCell(c);
                }

                foreach (var f in filas)
                    foreach (var col in f)
                        table.AddCell(new Phrase(col, fontRow));

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Historial_Entregas_{DateTime.Now:dd-MM-yyyy}.pdf");
            }
        }

        #endregion

        #region Historial de Insumos

        public JsonResult ObtenerHistorialInsumo(DateTime? fechaInicio, DateTime? fechaFin, string nombreInsumo = "")
        {
            var query = db.EntradaInsumos.AsQueryable();

            if (fechaInicio.HasValue)
                query = query.Where(i => i.FechaIngreso >= fechaInicio.Value);

            if (fechaFin.HasValue)
                query = query.Where(i => i.FechaIngreso <= fechaFin.Value);

            if (!string.IsNullOrEmpty(nombreInsumo))
                query = query.Where(i => i.Nombre.Contains(nombreInsumo));

            var resultado = query.Select(i => new
            {
                i.Nombre,
                i.Cantidad,
                i.Unidad,
                i.FechaIngreso,
                i.FechaVencimiento
            }).ToList();

            return Json(resultado, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public FileResult DescargarHistorialInsumoExcelFiltrado(List<List<string>> filas)
        {
            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Historial Insumos");
                string[] headers = { "Nombre", "Cantidad", "Unidad", "Fecha Ingreso", "Fecha Vencimiento" };

                for (int i = 0; i < headers.Length; i++)
                    ws.Cell(1, i + 1).Value = headers[i];

                int row = 2;
                foreach (var fila in filas)
                {
                    for (int col = 0; col < fila.Count; col++)
                        ws.Cell(row, col + 1).Value = fila[col];
                    row++;
                }

                var table = ws.Range(1, 1, row - 1, headers.Length).CreateTable();
                table.Theme = XLTableTheme.TableStyleMedium11;
                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Historial_Insumos_{DateTime.Now:dd-MM-yyyy}.xlsx");
                }
            }
        }

        [HttpPost]
        public FileResult DescargarHistorialInsumoPDFFiltrado(List<List<string>> filas)
        {
            using (var ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4.Rotate(), 20, 20, 20, 20);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                var fontTitle = FontFactory.GetFont("Arial", 16, Font.BOLD);
                var fontHeader = FontFactory.GetFont("Arial", 12, Font.BOLD);
                var fontRow = FontFactory.GetFont("Arial", 10);

                doc.Add(new Paragraph("Historial de Insumos (Filtrado)", fontTitle));
                doc.Add(new Paragraph(" "));

                PdfPTable table = new PdfPTable(5) { WidthPercentage = 100 };
                string[] headers = { "Nombre", "Cantidad", "Unidad", "Fecha Ingreso", "Fecha Vencimiento" };

                foreach (var h in headers)
                {
                    var cell = new PdfPCell(new Phrase(h, fontHeader))
                    {
                        BackgroundColor = BaseColor.LIGHT_GRAY,
                        Padding = 5,
                        HorizontalAlignment = Element.ALIGN_CENTER
                    };
                    table.AddCell(cell);
                }

                foreach (var fila in filas)
                {
                    foreach (var celda in fila)
                    {
                        table.AddCell(new PdfPCell(new Phrase(celda, fontRow)) { Padding = 4 });
                    }
                }

                doc.Add(table);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Historial_Insumos_{DateTime.Now:dd-MM-yyyy}.pdf");
            }
        }

        #endregion

        #region Usuarios

        [Gerente]
        public JsonResult ObtenerUsuarios()
        {
            var usuarios = db.Usuarios
                .Select(u => new
                {
                    u.UsuarioID,
                    u.Nombre,
                    u.Apellido,
                    u.Correo,
                    u.Usuario1,
                    u.Rol,
                    u.Estado
                })
                .ToList();

            return Json(usuarios, JsonRequestBehavior.AllowGet);
        }

        [Gerente]
        [HttpPost]
        public JsonResult AgregarUsuario(Usuario model)
        {
            try
            {
                // Si ModelState inválido, devolver detalles para depuración en el cliente
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(kvp => kvp.Value.Errors.Count > 0)
                        .Select(kvp => new { Field = kvp.Key, Errors = kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray() })
                        .ToArray();

                    return Json(new { success = false, message = "Datos inválidos.", modelState = errors });
                }

                // Si no se envió Usuario (username), generar uno automático
                if (string.IsNullOrWhiteSpace(model.Usuario1))
                {
                    model.Usuario1 = GenerarUsuarioBase(model.Nombre, model.Apellido);

                    // Asegurar unicidad agregando sufijo si ya existe
                    var baseUser = model.Usuario1;
                    int suffix = 1;
                    while (db.Usuarios.Any(u => u.Usuario1 == model.Usuario1))
                    {
                        model.Usuario1 = baseUser + suffix;
                        suffix++;
                    }
                }

                if (!string.IsNullOrEmpty(model.Password))
                    model.Password = PasswordHelper.Hash(model.Password);

                db.Usuarios.Add(model);
                db.SaveChanges();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("AgregarUsuario error: " + ex);
                return Json(new { success = false, message = "Error al guardar el usuario. Intenta de nuevo." });
            }
        }

        // Helper simple para generar un username base
        // Acepta "true"/"false" (valores del formulario) y también "1"/"0"
        private static bool EsVerdadero(string valor)
        {
            return valor == "1" || string.Equals(valor, "true", StringComparison.OrdinalIgnoreCase);
        }

        private string GenerarUsuarioBase(string nombre, string apellido)
        {
            nombre = (nombre ?? "").Trim().ToLowerInvariant();
            apellido = (apellido ?? "").Trim().ToLowerInvariant();

            // Quitar espacios y caracteres no alfanuméricos básicos
            string clean(string s) => new string(s.Where(c => char.IsLetterOrDigit(c)).ToArray());

            var n = clean(nombre);
            var a = clean(apellido);

            if (string.IsNullOrEmpty(n) && string.IsNullOrEmpty(a))
                return "usuario" + DateTime.Now.Ticks.ToString().Substring(0, 4);

            // Ejemplo: primeros 2 letras del nombre + apellido (o lo que haya)
            var part1 = n.Length >= 2 ? n.Substring(0, 2) : n;
            var baseUser = (part1 + a).Trim();

            if (string.IsNullOrEmpty(baseUser))
                baseUser = "usuario";

            // limitar longitud razonable
            return baseUser.Length > 20 ? baseUser.Substring(0, 20) : baseUser;
        }

        [Gerente]
        [HttpPost]
        public JsonResult ActualizarUsuario(Usuario model)
        {
            try
            {
                var usuario = db.Usuarios.Find(model.UsuarioID);
                if (usuario == null)
                    return Json(new { success = false, message = "Usuario no encontrado." });

                usuario.Nombre = model.Nombre;
                usuario.Apellido = model.Apellido;
                usuario.Correo = model.Correo;

                // No tocar ni actualizar Usuario1 (campo de nombre de usuario) — se ignora intencionalmente
                // El formulario envía Rol y Estado como "true"/"false" (antes se convertían a int y fallaba)
                usuario.Rol = EsVerdadero(Request["Rol"]);
                usuario.Estado = EsVerdadero(Request["Estado"]);

                // Restablecer contraseña: solo si el gerente escribe una nueva
                var nuevaPassword = Request["NuevaPassword"];
                if (!string.IsNullOrWhiteSpace(nuevaPassword))
                {
                    if (nuevaPassword.Length < 6)
                        return Json(new { success = false, message = "La nueva contraseña debe tener al menos 6 caracteres." });
                    usuario.Password = PasswordHelper.Hash(nuevaPassword);
                }

                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ActualizarUsuario error: " + ex);
                return Json(new { success = false, message = "Error al actualizar el usuario. Intenta de nuevo." });
            }
        }

        [Gerente]
        [HttpGet]
        public JsonResult ObtenerUsuarioPorID(int id)
        {
            var usuario = db.Usuarios
                .Where(u => u.UsuarioID == id)
                .Select(u => new
                {
                    u.UsuarioID,
                    u.Nombre,
                    u.Apellido,
                    u.Correo,
                    u.Usuario1,
                    u.Rol,
                    u.Estado
                })
                .FirstOrDefault();

            return Json(usuario, JsonRequestBehavior.AllowGet);
        }

        [Gerente]
        [HttpPost]
        public JsonResult EliminarUsuario(int id)
        {
            try
            {
                var usuario = db.Usuarios.Find(id);
                if (usuario == null)
                {
                    return Json(new { success = false, message = "Usuario no encontrado." });
                }

                db.Usuarios.Remove(usuario);
                db.SaveChanges();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EliminarUsuario error: " + ex);
                return Json(new { success = false, message = "Error al eliminar el usuario. Intenta de nuevo." });
            }
        }

        #endregion
    }
}