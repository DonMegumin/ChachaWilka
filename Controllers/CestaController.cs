using System.Security.Claims;
using ChachaWilka.Data;
using ChachaWilka.Models;
using ChachaWilka.Services;
using ChachaWilka.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChachaWilka.Controllers;

public class CestaController(AppDbContext db, CarritoTienda carrito, PedidosTienda pedidos) : Controller
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> VistaRapida() =>
        PartialView("_VistaRapida", await carrito.CalcularAsync(carrito.Leer(HttpContext.Session)));

    public async Task<IActionResult> Index()
    {
        var seleccion = carrito.Leer(HttpContext.Session);
        return View(new CestaVM(await carrito.CalcularAsync(seleccion),
            await db.Ajustes.AsNoTracking().SingleOrDefaultAsync() ?? new()));
    }

    public async Task<IActionResult> Combo(string? categoria)
    {
        categoria = categoria == CatalogoMarca.Cremas ? categoria : CatalogoMarca.Licores;
        var ajustes = await db.Ajustes.AsNoTracking().SingleOrDefaultAsync() ?? new();
        var opcion = await db.productos.AsNoTracking().Where(p => p.Activo && p.Categorias.Activa &&
            p.Categorias.Nombre_Categoria == categoria && p.Stock > p.Reservado && p.Precio > 0).OrderBy(p => p.Nombre).ToListAsync();
        return View(new ComboVM(categoria, opcion, CarritoTienda.PrecioCombo(ajustes, categoria), ajustes.PermitirRepeticiones));
    }

    [HttpPost]
    public async Task<IActionResult> Agregar(int id, string? categoria, bool vistaRapida = false)
    {
        if (!ModelState.IsValid || id <= 0)
            return ErrorAgregar("Elige un producto válido.", categoria, vistaRapida);
        var seleccion = carrito.Leer(HttpContext.Session);
        var nuevaCantidad = seleccion.Botellas.GetValueOrDefault(id) + 1;
        if (nuevaCantidad > 99 || seleccion.Botellas.Count >= 40 && !seleccion.Botellas.ContainsKey(id))
            return ErrorAgregar("Llegaste al límite de unidades de la cesta.", categoria, vistaRapida);
        seleccion.Botellas[id] = nuevaCantidad;
        var calculado = await carrito.CalcularAsync(seleccion);
        if (calculado.Errores.Count > 0)
            return ErrorAgregar(calculado.Errores[0], categoria, vistaRapida);
        carrito.Guardar(HttpContext.Session, seleccion);
        if (vistaRapida) return PartialView("_VistaRapida", calculado);
        TempData["Aviso"] = "Añadido a tu cesta.";
        return Coleccion(categoria);
    }

    [HttpPost]
    public async Task<IActionResult> AgregarCombo(string categoria, int[] seleccion)
    {
        var cesta = carrito.Leer(HttpContext.Session);
        if (!ModelState.IsValid || seleccion.Length != 4 || seleccion.Any(id => id <= 0) ||
            cesta.Combos.Count >= 10 || categoria is not (CatalogoMarca.Cremas or CatalogoMarca.Licores))
            return Aviso("Selecciona cuatro sabores de la misma colección.", () => RedirectToAction(nameof(Combo), new { categoria }));
        cesta.Combos.Add(new SeleccionCombo(Guid.NewGuid(), categoria, seleccion));
        var calculado = await carrito.CalcularAsync(cesta);
        if (calculado.Errores.Count > 0)
            return Aviso(calculado.Errores[0], () => RedirectToAction(nameof(Combo), new { categoria }));
        carrito.Guardar(HttpContext.Session, cesta);
        TempData["Aviso"] = "La caja está en tu cesta.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cambiar(int id, int cantidad)
    {
        var seleccion = carrito.Leer(HttpContext.Session);
        if (!ModelState.IsValid || !seleccion.Botellas.ContainsKey(id) || cantidad is < 1 or > 99)
            return Aviso("Ingresa una cantidad entre 1 y 99.", () => RedirectToAction(nameof(Index)));
        var producto = await db.productos.FindAsync(id);
        if (producto is null || cantidad > producto.Disponible)
            return Aviso("Esa cantidad supera el stock disponible.", () => RedirectToAction(nameof(Index)));
        seleccion.Botellas[id] = cantidad;
        var calculado = await carrito.CalcularAsync(seleccion);
        if (calculado.Errores.Count > 0)
            return Aviso(calculado.Errores[0], () => RedirectToAction(nameof(Index)));

        carrito.Guardar(HttpContext.Session, seleccion);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Quitar(int? id, Guid? combo, bool vistaRapida = false)
    {
        if (!ModelState.IsValid || (id is null) == (combo is null) || id is <= 0 || combo == Guid.Empty)
            return vistaRapida ? Conflict(new { mensaje = "Elige un artículo válido de tu cesta." })
                : Aviso("Elige un artículo válido de tu cesta.", () => RedirectToAction(nameof(Index)));
        var seleccion = carrito.Leer(HttpContext.Session);
        if (id is int producto)
            seleccion.Botellas.Remove(producto);
        if (combo is Guid paquete)
            seleccion.Combos.RemoveAll(c => c.Id == paquete);
        carrito.Guardar(HttpContext.Session, seleccion);
        if (vistaRapida) return PartialView("_VistaRapida", await carrito.CalcularAsync(seleccion));
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RolesTienda.Cliente), HttpPost]
    public async Task<IActionResult> Confirmar(Guid clave, long totalCentimos)
    {
        if (!ModelState.IsValid || clave == Guid.Empty || totalCentimos <= 0)
            return Aviso("Revisa los datos de tu cesta antes de confirmar.", () => RedirectToAction(nameof(Index)));
        var cliente = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (await pedidos.ConfirmadoAsync(cliente, clave) is { } anterior)
            return RedirectToAction("Detalle", "Pedidos", new { id = anterior });

        var seleccion = carrito.Leer(HttpContext.Session);
        if (seleccion.Confirmacion != clave)
            return Aviso("Tu cesta cambió. Revisa el contenido antes de confirmar.", () => RedirectToAction(nameof(Index)));
        try
        {
            var id = await pedidos.CrearAsync(seleccion, cliente, totalCentimos / 100m);
            carrito.Vaciar(HttpContext.Session);
            return RedirectToAction("Detalle", "Pedidos", new { id });
        }
        catch (ReglaTiendaException ex)
        {
            return Aviso(ex.Message, () => RedirectToAction(nameof(Index)));
        }
    }

    private IActionResult ErrorAgregar(string mensaje, string? categoria, bool vistaRapida) =>
        vistaRapida ? Conflict(new { mensaje }) : Aviso(mensaje, () => Coleccion(categoria));

    private IActionResult Coleccion(string? categoria) =>
        RedirectToAction("Coleccion", "Home", new { categoria }, "coleccion");

    private IActionResult Aviso(string mensaje, Func<IActionResult> destino)
    {
        TempData["Error"] = mensaje;
        return destino();
    }
}
