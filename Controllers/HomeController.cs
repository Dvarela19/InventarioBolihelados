using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Runtime.Caching;
using System.Web.Mvc;
using System.Web.Security;
using Tesis_Dylan.Helpers;
using Tesis_Dylan.Models;
using System.Web.Helpers;

namespace Tesis_Dylan.Controllers
{
    public class HomeController : Controller
    {
        private DB_OasisEntities db = new DB_OasisEntities();

        private static readonly MemoryCache _loginCache = MemoryCache.Default;
        private const int MaxLoginAttempts = 5;
        private const int LockoutMinutes = 15;

        public ActionResult Index()
        {
            ViewBag.Title = "Iniciar Sesión - Oasis";
            return View();
        }

        // GET: /Home/Register
        [HttpGet]
        public ActionResult Register()
        {
            ViewBag.Title = "Crear cuenta - Oasis";
            return View();
        }

        // POST: /Home/Register
        [HttpPost]
        public JsonResult Register(string nombre, string apellido, string correo, string usuario, string password)
        {
            // Validación manual del token antifalsificación para peticiones JSON (token enviado en cabecera X-RequestVerificationToken)
            try
            {
                var cookieToken = Request.Cookies["__RequestVerificationToken"]?.Value;
                var headerToken = Request.Headers["X-RequestVerificationToken"];
                AntiForgery.Validate(cookieToken, headerToken);
            }
            catch (HttpAntiForgeryException)
            {
                return Json(new { success = false, message = "Token CSRF inválido o ausente." });
            }
            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
                return Json(new { success = false, message = "Completa los campos requeridos." });

            try
            {
                // Normalizar correo y usuario
                var emailNormalized = correo.Trim().ToLowerInvariant();
                var username = usuario.Trim();

                // Verificar existencia
                if (db.Usuarios.Any(u => u.Correo == emailNormalized))
                    return Json(new { success = false, message = "Ya existe una cuenta con ese correo." });

                if (db.Usuarios.Any(u => u.Usuario1 == username))
                    return Json(new { success = false, message = "El nombre de usuario ya está en uso." });

                var nuevo = new Usuario
                {
                    Nombre = nombre?.Trim(),
                    Apellido = apellido?.Trim(),
                    Correo = emailNormalized,
                    Usuario1 = username,
                    Password = PasswordHelper.Hash(password),
                    Rol = false,
                    Estado = true
                };

                db.Usuarios.Add(nuevo);
                db.SaveChanges();

                return Json(new { success = true, message = "Usuario creado correctamente." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Register error: " + ex);
                return Json(new { success = false, message = "Error al crear usuario. Intenta de nuevo." });
            }
        }

        [HttpPost]
        public JsonResult Login(string email, string password)
        {
            if (IsLockedOut(email))
                return Json(new { success = false, message = "Demasiados intentos fallidos. Intenta de nuevo en 15 minutos." });

            var usuario = db.Usuarios
                .FirstOrDefault(u => u.Correo == email && u.Estado == true);

            if (usuario != null && PasswordHelper.Verify(password, usuario.Password))
            {
                // Migración automática: si la contraseña estaba en texto plano, se hashea ahora
                if (!usuario.Password.StartsWith("PBKDF2:"))
                {
                    usuario.Password = PasswordHelper.Hash(password);
                    db.SaveChanges();
                }

                ClearAttempts(email);
                FormsAuthentication.SetAuthCookie(usuario.Usuario1, false);

                // Guardar en sesión
                Session["Nombre"] = usuario.Nombre;
                Session["Rol"] = usuario.Rol;

                // Retornar JSON según el rol
                if (usuario.Rol == true)
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Gerente", "Gerente") });
                }
                else
                {
                    return Json(new { success = true, redirectUrl = Url.Action("Empleado", "Empleado") });
                }
            }
            else
            {
                RegisterFailedAttempt(email);
                return Json(new { success = false, message = "Credenciales inválidas o usuario inactivo." });
            }
        }

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            return RedirectToAction("index", "Home");
        }

        // --- Nuevo: Restablecer contraseña sin enviar correo ---
        [HttpGet]
        public ActionResult ForgotPasswordNoEmail()
        {
            ViewBag.Title = "Restablecer contraseña (sin correo) - Oasis";
            return View();
        }

        [HttpPost]
        public JsonResult ForgotPasswordNoEmail(string email, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Json(new { success = false, message = "Introduce un correo válido." });

            var resetKey = "reset_" + email.Trim().ToLowerInvariant();
            if ((_loginCache.Get(resetKey) as int? ?? 0) >= 3)
                return Json(new { success = false, message = "Demasiados intentos de restablecimiento. Intenta en 15 minutos." });

            var usuario = db.Usuarios
                .FirstOrDefault(u => u.Correo == email && u.Estado == true);

            if (usuario == null)
            {
                var intentos = (_loginCache.Get(resetKey) as int? ?? 0) + 1;
                _loginCache.Set(resetKey, intentos, DateTimeOffset.UtcNow.AddMinutes(LockoutMinutes));
                return Json(new { success = false, message = "No se encontró una cuenta con ese correo." });
            }

            if (string.IsNullOrWhiteSpace(newPassword))
                return Json(new { success = false, message = "La nueva contraseña no puede estar vacía." });

            usuario.Password = PasswordHelper.Hash(newPassword);

            try
            {
                db.SaveChanges();
                _loginCache.Remove(resetKey);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ForgotPasswordNoEmail error: " + ex);
                return Json(new { success = false, message = "Error al guardar. Intenta de nuevo." });
            }

            return Json(new { success = true, message = "Contraseña actualizada correctamente." });
        }
        // --- Fin: Restablecer contraseña sin enviar correo ---

        public ActionResult Reportes()
        {
            return View();
        }

        public ActionResult ReportesEmpleado()
        {
            return View();
        }

        public ActionResult Sabores()
        {
            ViewBag.Sabores = db.Sabores.OrderBy(s => s.Nombre).ToList();
            return View();
        }

        public ActionResult Pedidos()
        {
            return View();
        }


        public ActionResult EntradaInsumos()
        {
            return View();
        }

        public ActionResult EntradaInsumoEmpleado()
        {
            return View();
        }
        public ActionResult PedidosEmpleado()
        {
            return View();
        }
        public ActionResult SaboresEmpleado()
        {
            return View();
        }
        #region Productos

        public ActionResult ListarProductos()
        {
            var productos = db.Productoes
                .Where(p => p.StockActual > 0)
                .ToList();

            return Json(productos, JsonRequestBehavior.AllowGet);
        }

        public JsonResult ObtenerTotalSabores()
        {
            // Contar los productos en la tabla Producto
            int totalSabores = db.Productoes.Count();
            return Json(totalSabores, JsonRequestBehavior.AllowGet);
        }
        public JsonResult ObtenerStockTotalProductos()
        {
            int stockTotal = db.Productoes
                .Where(p => p.StockActual > 0)
                .Select(p => (int?)p.StockActual)
                .Sum() ?? 0;

            return Json(stockTotal, JsonRequestBehavior.AllowGet);
        }


        #endregion

        #region Insumos
        [HttpPost]
        public JsonResult GuardarInsumo(string Nombre, decimal Cantidad, string Unidad, DateTime? FechaVencimiento)
        {
            if (Cantidad <= 0)
                return Json(new { success = false, error = "La cantidad debe ser mayor a cero." });

            try
            {
                // Normalizar unidad sin convertir cantidad
                var unidadNormalized = NormalizeUnit(Unidad, ref Cantidad);

                var nuevoInsumo = new EntradaInsumo
                {
                    Nombre = (Nombre ?? "").ToUpperInvariant(),
                    Cantidad = Cantidad,          // SE GUARDA TAL COMO SE INGRESA
                    Unidad = unidadNormalized,    // Gramos, Mililitros, etc.
                    FechaIngreso = DateTime.Now,
                    FechaVencimiento = FechaVencimiento
                };

                db.EntradaInsumos.Add(nuevoInsumo);
                db.SaveChanges();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("GuardarInsumo error: " + ex);
                return Json(new { success = false, error = "Error al guardar el insumo. Intenta de nuevo." });
            }
        }

        // Helper privado en el mismo controller
        private string NormalizeUnit(string unidadInput, ref decimal cantidad)
        {
            if (string.IsNullOrWhiteSpace(unidadInput))
                return unidadInput;

            var u = unidadInput.Trim().ToLowerInvariant();

            switch (u)
            {
                case "mg":
                case "miligramo":
                case "miligramos":
                    cantidad = cantidad / 1000m;
                    return "Gramos";

                case "g":
                case "gramo":
                case "gramos":
                    return "Gramos";

                case "kg":
                case "kilogramo":
                case "kilogramos":
                    return "Kilogramos";

                case "ml":
                case "mililitro":
                case "mililitros":
                    return "Mililitros";

                case "l":
                case "litro":
                case "litros":
                    return "Litros";

                // TRATAR EMPAQUES COMO UNIDADES (sin conversión)
                case "unidad":
                case "unidades":
                case "ud":
                case "uds":
                case "pieza":
                case "piezas":
                    return "Unidades";

                default:
                    return unidadInput;
            }
        }
        public JsonResult ListarInsumos()
        {
            var insumos = db.EntradaInsumos
                .OrderByDescending(i => i.FechaIngreso)
                .ToList() // 👈 AQUÍ se ejecuta SQL
                .Select(i => new
                {
                    i.Nombre,
                    i.Cantidad,
                    i.Unidad,
                    FechaIngreso = i.FechaIngreso.HasValue
                        ? i.FechaIngreso.Value.ToString("dd/MM/yyyy HH:mm")
                        : "",
                    FechaVencimiento = i.FechaVencimiento.HasValue
                        ? i.FechaVencimiento.Value.ToString("dd/MM/yyyy")
                        : ""
                })
                .ToList();

            return Json(insumos, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        public JsonResult ObtenerInsumosCatalogo()
        {
            var insumos = db.Insumos
                .OrderBy(i => i.Producto_Insumo)
                .Select(i => new { i.ID, Nombre = i.Producto_Insumo })
                .ToList();
            return Json(insumos, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult EliminarInsumosVencidos()
        {
            try
            {
                var hoy = DateTime.Today;
                var vencidos = db.EntradaInsumos
                    .Where(i => DbFunctions.TruncateTime(i.FechaVencimiento) <= hoy)
                    .ToList();

                var eliminadosDetalle = new List<object>();

                foreach (var insumo in vencidos)
                {
                    var historial = new InventarioHistorial
                    {
                        NombreInsumo = insumo.Nombre,
                        CantidadDescontada = insumo.Cantidad.HasValue ? (int?)Convert.ToInt32(insumo.Cantidad.Value) : null,
                        Unidad = insumo.Unidad,
                        FechaIngreso = insumo.FechaIngreso,
                        FechaDescuento = DateTime.Now,
                        FechaVencimiento = insumo.FechaVencimiento,
                        FechaAgotado = null
                    };
                    db.InventarioHistorials.Add(historial);

                    eliminadosDetalle.Add(new
                    {
                        Nombre = insumo.Nombre,
                        FechaVencimiento = insumo.FechaVencimiento?.ToString("dd/MM/yyyy")
                    });
                }

                if (vencidos.Any())
                {
                    db.EntradaInsumos.RemoveRange(vencidos);
                    db.SaveChanges();
                }

                return Json(new { success = true, eliminados = vencidos.Count, detalles = eliminadosDetalle });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EliminarInsumosVencidos error: " + ex);
                return Json(new { success = false, message = "Error al eliminar insumos vencidos." });
            }
        }
        [HttpPost]
        public JsonResult EliminarInsumosAgotados()
        {
            try
            {
                var agotados = db.EntradaInsumos
                    .Where(i => i.Cantidad <= 0)
                    .ToList();

                var detalles = new List<object>();

                foreach (var insumo in agotados)
                {
                    // Registramos historial indicando que el lote quedó agotado ahora
                    var cantidadEntera = insumo.Cantidad.HasValue ? (int?)Convert.ToInt32(Math.Round(insumo.Cantidad.Value)) : null;

                    var historial = new InventarioHistorial
                    {
                        NombreInsumo = insumo.Nombre,
                        CantidadDescontada = cantidadEntera,
                        Unidad = insumo.Unidad,
                        FechaIngreso = insumo.FechaIngreso,
                        FechaDescuento = DateTime.Now,
                        FechaVencimiento = insumo.FechaVencimiento,
                        FechaAgotado = DateTime.Now
                    };
                    db.InventarioHistorials.Add(historial);

                    detalles.Add(new
                    {
                        Nombre = insumo.Nombre,
                        FechaAgotado = DateTime.Now.ToString("dd/MM/yyyy")
                    });
                }

                if (agotados.Any())
                {
                    db.EntradaInsumos.RemoveRange(agotados);
                    db.SaveChanges();
                }

                return Json(new { success = true, eliminados = agotados.Count, detalles = detalles });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EliminarInsumosAgotados error: " + ex);
                return Json(new { success = false, message = "Error al eliminar insumos agotados." });
            }
        }
        #endregion

        #region Brute Force Protection

        private bool IsLockedOut(string email)
        {
            var key = "login_" + (email ?? "").Trim().ToLowerInvariant();
            return (_loginCache.Get(key) as int? ?? 0) >= MaxLoginAttempts;
        }

        private void RegisterFailedAttempt(string email)
        {
            var key = "login_" + (email ?? "").Trim().ToLowerInvariant();
            var attempts = (_loginCache.Get(key) as int? ?? 0) + 1;
            _loginCache.Set(key, attempts, DateTimeOffset.UtcNow.AddMinutes(LockoutMinutes));
        }

        private void ClearAttempts(string email)
        {
            _loginCache.Remove("login_" + (email ?? "").Trim().ToLowerInvariant());
        }

        #endregion

        #region Sabores
        public ActionResult ListaProductos()
        {
            var productos = db.Productoes
            .OrderByDescending(p => p.ProductoID)
            .Select(p => new
            {
                p.Nombre,
                p.Descripcion,
                p.StockActual,
            }).ToList();

            return Json(productos, JsonRequestBehavior.AllowGet);
        }

        public ActionResult Sabore()
        {
            using (var db = new DB_OasisEntities())
            {
                ViewBag.Sabores = db.Sabores.ToList();
            }
            return View();
        }
        [HttpGet]
        public JsonResult ObtenerSabores()
        {
            using (var db = new DB_OasisEntities())
            {
                var sabores = db.Sabores
                    .OrderBy(s => s.Nombre)
                    .Select(s => new { s.SaborID, s.Nombre })
                    .ToList();
                return Json(sabores, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult AgregarSabor(string nombre, int saborizante, int azucar, int agua, int lechePolvo)
        {
            using (var db = new DB_OasisEntities())
            {
                if (db.Sabores.Any(s => s.Nombre == nombre))
                    return Json(new { success = false, message = "El sabor ya existe." });

                var sabor = new Sabore { Nombre = nombre };
                db.Sabores.Add(sabor);
                db.SaveChanges();

                var receta = new Receta
                {
                    ProductoNombre = nombre,
                    Saborizante = saborizante,
                    Azucar = azucar,
                    Agua = agua,
                    LechePolvo = lechePolvo,
                    Empaque = 1 
                };
                db.Recetas.Add(receta);
                db.SaveChanges();

                return Json(new { success = true, sabor = sabor });
            }
        }
        [HttpPost]
        public JsonResult AgregarSaborConReceta(string nombre, int saborizante, int azucar, int agua, int lechePolvo, int empaque)
        {
            using (var db = new DB_OasisEntities())
            {
                if (db.Sabores.Any(s => s.Nombre == nombre))
                    return Json(new { success = false, message = "El sabor ya existe." });

                var sabor = new Sabore { Nombre = nombre };
                db.Sabores.Add(sabor);
                db.SaveChanges();

                var receta = new Receta
                {
                    ProductoNombre = nombre,
                    Saborizante = saborizante,
                    Azucar = azucar,
                    Agua = agua,
                    LechePolvo = lechePolvo,
                    Empaque = empaque
                };
                db.Recetas.Add(receta);
                db.SaveChanges();

                return Json(new { success = true, sabor = sabor });
            }
        }



        #endregion
    }

}