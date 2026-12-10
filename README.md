# Bolihelados Oasis – Sistema de Inventario

Sistema web para controlar el inventario, la producción y los pedidos de **Bolihelados Oasis**, un negocio de bolihelados en Costa Rica. Proyecto académico de Ingeniería en Sistemas (UCEM, 2025).

> Web app to manage inventory, production and customer orders for a small ice-pop business. Built with ASP.NET MVC 5, Entity Framework 6 and SQL Server.

![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![ASP.NET MVC](https://img.shields.io/badge/ASP.NET%20MVC%205-512BD4?logo=dotnet&logoColor=white)
![Entity Framework](https://img.shields.io/badge/Entity%20Framework%206-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap%205-7952B3?logo=bootstrap&logoColor=white)

## Capturas

<sub>Con datos de demostración ficticios.</sub>

| Panel del gerente, con alertas de insumos | Productos y sabores |
|---|---|
| ![Panel del gerente con la tabla de productos y una alerta de insumo crítico](docs/panel-gerente.png) | ![Gestión de productos con la lista de sabores y su stock](docs/productos.png) |
| **Pedidos de clientes** | **Reportes con exportación a Excel y PDF** |
| ![Registro de pedidos y tabla de pedidos pendientes y completados](docs/pedidos.png) | ![Inventario de paquetes e historial de entregas con botones de Excel y PDF](docs/reportes.png) |

## Funcionalidades

- **Dos roles con vistas separadas:** gerente y empleado.
- **Insumos:** entrada de materia prima con fecha de vencimiento y limpieza de insumos vencidos o agotados.
- **Alertas para el gerente:** insumos con poco stock, próximos a vencer y vencidos.
- **Sabores y recetas:** cada sabor tiene su receta (saborizante, azúcar, agua, leche en polvo y empaque).
- **Producción:** al registrar un lote se descuentan automáticamente los insumos según la receta, dentro de una transacción.
- **Clientes y pedidos:** clientes por provincia, pedidos con varios productos y entregas por día.
- **Reportes con filtros** por fecha y producto, exportables a **Excel** y **PDF**: historial de inventario, inventario de paquetes, historial de insumos y entregas.
- **Usuarios:** el gerente crea y actualiza cuentas.

## Stack

| Capa | Tecnología |
|---|---|
| Backend | C#, ASP.NET MVC 5 (.NET Framework 4.7.2) |
| Datos | Entity Framework 6 (Database First, `.edmx`), SQL Server |
| Frontend | Razor, Bootstrap 5, jQuery y AJAX contra endpoints JSON |
| Reportes | ClosedXML (Excel) e iTextSharp (PDF) |

## Detalles técnicos

- **Toda la aplicación exige sesión iniciada** (Forms Authentication con un filtro `Authorize` global); solo el inicio de sesión, el registro y la página de ayuda para restablecer la contraseña son públicos.
- **Control por rol:** las funciones de gerente (usuarios y reportes del gerente) se protegen con un filtro propio (`Filters/GerenteAttribute.cs`).
- **Las cuentas nuevas quedan inactivas** hasta que un gerente las activa, y solo el gerente puede restablecer contraseñas.
- Contraseñas guardadas con **hash PBKDF2** y sal aleatoria, comparadas en tiempo constante (`PasswordHelper.cs`).
- **Bloqueo temporal** de 15 minutos tras varios intentos fallidos de inicio de sesión.
- La cadena de conexión vive en un archivo aparte que no se sube al repositorio.

## Cómo ejecutarlo

**Requisitos:** Windows, Visual Studio 2022 con la carga de trabajo "Desarrollo de ASP.NET y web", .NET Framework 4.7.2 y SQL Server (Express o LocalDB).

1. Crea una base de datos llamada `DB_Oasis` y ejecuta `Database/DB_Oasis_schema.sql` (el script empieza con `USE [DB_Oasis]`).
2. Copia `connectionStrings.example.config` como `connectionStrings.config` y cambia `TU_SERVIDOR\TU_INSTANCIA` por tu instancia, por ejemplo `.\SQLEXPRESS`.
3. Abre `Tesis_Dylan.sln`, restaura los paquetes NuGet y ejecuta con IIS Express (F5).
4. Crea una cuenta desde la pantalla de registro. Las cuentas nuevas son de empleado y quedan inactivas; para el primer gerente, ejecuta en SQL Server:
   ```sql
   UPDATE Usuario SET Rol = 1, Estado = 1 WHERE Correo = 'tu-correo@ejemplo.com';
   ```
   A partir de ahí, ese gerente activa al resto de cuentas desde **Usuarios**.

## Estructura

```
Controllers/   Lógica de cada módulo (inicio de sesión, clientes, producción, reportes...)
Models/        Modelo de Entity Framework (DB_Oasis.edmx) y entidades
Views/         Vistas Razor por rol
Filters/       Filtro de rol de gerente
Database/      Script de creación de la base de datos
PasswordHelper.cs  Hash y verificación de contraseñas
```

## Autor

**Dylan Varela Montero** · Full-Stack .NET Developer · [LinkedIn](https://www.linkedin.com/in/dylan-varela)
