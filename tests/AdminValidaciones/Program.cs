using System.ComponentModel.DataAnnotations;
using ChachaWilka.Controllers;
using ChachaWilka.Data;
using ChachaWilka.Models;
using ChachaWilka.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

static void Exigir(bool cumple, string descripcion)
{
    if (!cumple) throw new Exception("Falló: " + descripcion);
    Console.WriteLine("OK: " + descripcion);
}

static bool Valido(object modelo)
{
    var errores = new List<ValidationResult>();
    return Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true);
}

static AdministracionController Admin()
{
    var contexto = new DefaultHttpContext();
    return new AdministracionController(null!, null!, null!, null!)
    {
        ControllerContext = new ControllerContext { HttpContext = contexto },
        TempData = new TempDataDictionary(contexto, new MemoriaTemp())
    };
}

static OperacionController Operacion()
{
    var contexto = new DefaultHttpContext();
    return new OperacionController(null!, null!)
    {
        ControllerContext = new ControllerContext { HttpContext = contexto },
        TempData = new TempDataDictionary(contexto, new MemoriaTemp())
    };
}

foreach (var nombre in new[] { "", "   ", "0000", "....", ",,,,", "Licor 25 <3>" })
    Exigir(!Valido(new ProductoVM { Nombre = nombre, Descripcion = "Una descripción válida", CategoriaId = 1, Precio = 10 }), $"nombre de producto inválido: '{nombre}'");
foreach (var precio in new[] { 0m, -1m, 100000m })
    Exigir(!Valido(new ProductoVM { Nombre = "Licor de café", Descripcion = "Una descripción válida", CategoriaId = 1, Precio = precio }), $"precio de producto inválido: {precio}");
Exigir(Valido(new ProductoVM { Nombre = "Licor de café", Descripcion = "Una descripción válida", CategoriaId = 1, Precio = 0.01m }), "producto válido con precio mínimo");
foreach (var correo in new[] { "", "   ", "sin-arroba", ".", "@@", "000000.00@0000.000", "ana@dominio..com" })
    Exigir(!Valido(new CuentaPersonalVM { Nombre = "Persona", Correo = correo, Clave = "ClaveDePrueba123", Rol = "Empleado" }), $"correo inválido: '{correo}'");
Exigir(!Valido(new CuentaPersonalVM { Nombre = "Persona", Correo = "personal@example.com", Clave = "corta", Rol = "Empleado" }), "contraseña corta");
Exigir(!Valido(new CuentaPersonalVM { Nombre = "Ana123", Correo = "ana@example.com", Clave = "Clave de prueba #12", Rol = "Empleado" }), "nombre de persona con cifras");
Exigir(Valido(new CuentaPersonalVM { Nombre = "María-José D’Ávila", Correo = "ana+ventas@example.com", Clave = "Clave de prueba #12", Rol = "Empleado" }), "nombre con tildes y correo válido con etiqueta");
Exigir(!ValidacionTienda.EsTelefono("999999999") && ValidacionTienda.EsTelefono("+51994040462"), "teléfono válido y rechazo de cifras idénticas");
Exigir(Valido(new AjustesTienda { PrecioCombo = 0, PrecioComboCremas = 0 }), "cero permitido para ocultar cajas");
Exigir(!Valido(new AjustesTienda { PrecioCombo = -1 }), "precio de caja negativo");
Exigir(!Valido(new AjustesTienda { PrecioCombo = 10000.01m }), "precio de caja por encima del límite");
var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=Prueba;Integrated Security=true").Options;
using (var db = new AppDbContext(opciones))
{
    var fecha = new DateOnly(2026, 1, 1);
    var consulta = db.pedidos.Where(p => p.Fecha >= fecha).GroupBy(p => p.Fecha)
        .Select(g => new { Fecha = g.Key, Cantidad = g.Count() }).OrderBy(x => x.Fecha).ToQueryString();
    Exigir(consulta.Contains("GROUP BY"), "consulta del dashboard traducida a SQL Server");
}

var admin = Admin();
admin.ModelState.AddModelError("activo", "No es un booleano válido");
Exigir(await admin.CambiarCuenta(1, "Empleado", false) is RedirectToActionResult && admin.TempData.ContainsKey("Error"), "rechazar cambio de cuenta con booleano inválido antes de consultar la base");
admin = Admin();
admin.ModelState.AddModelError("activa", "No es un booleano válido");
Exigir(await admin.Categoria(1, "Licores", false) is RedirectToActionResult && admin.TempData.ContainsKey("Error"), "rechazar categoría con booleano inválido");
admin = Admin();
admin.ModelState.AddModelError("cantidad", "No es un entero válido");
Exigir(await admin.Stock(1, 0, "Ajuste") is RedirectToActionResult && admin.TempData.ContainsKey("Error"), "rechazar cantidad de stock inválida");
admin = Admin();
admin.ModelState.AddModelError("desde", "Fecha inválida");
Exigir(await admin.Reportes(null, null) is RedirectToActionResult && admin.TempData.ContainsKey("Error"), "rechazar fecha de reporte inválida");
admin = Admin();
admin.HttpContext.Request.ContentType = "application/x-www-form-urlencoded";
admin.HttpContext.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>());
Exigir(await admin.Ajustes(new AjustesTienda(), null) is ViewResult && !admin.ModelState.IsValid, "rechazar precios de caja ausentes");
admin = Admin();
admin.HttpContext.Request.ContentType = "application/x-www-form-urlencoded";
admin.HttpContext.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { ["PrecioCombo"] = ",", ["PrecioComboCremas"] = "." });
admin.ModelState.AddModelError("PrecioCombo", "Importe inválido");
admin.ModelState.AddModelError("PrecioComboCremas", "Importe inválido");
Exigir(await admin.Ajustes(new AjustesTienda(), null) is ViewResult && !admin.ModelState.IsValid, "rechazar importes con coma o punto sin cifras");
var operacion = Operacion();
operacion.ModelState.AddModelError("aprobar", "No es un booleano válido");
Exigir(await operacion.Revisar(1, 1, false, false, "motivo") is RedirectToActionResult && operacion.TempData.ContainsKey("Error"), "rechazar revisión con booleano inválido");

Console.WriteLine("Pruebas de validación completadas sin conexión a la base de datos.");

sealed class MemoriaTemp : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
