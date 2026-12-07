using System.Diagnostics;
using ChachaWilka.Data;
using ChachaWilka.Models;
using ChachaWilka.Services;
using ChachaWilka.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ChachaWilka.Controllers;

public class HomeController(AppDbContext db, CarritoTienda carrito, ILogger<HomeController> logger) : Controller
{
    public Task<IActionResult> Index(string? categoria, bool soloColeccion = false) =>
        !soloColeccion && !string.IsNullOrWhiteSpace(categoria)
            ? Task.FromResult<IActionResult>(RedirectToAction(nameof(Coleccion), new { categoria }))
            : MostrarCatalogo(categoria, soloColeccion, false);

    public Task<IActionResult> Coleccion(string? categoria, bool soloColeccion = false) =>
        MostrarCatalogo(categoria, soloColeccion, true);

    public async Task<IActionResult> Cajas()
    {
        try
        {
            var ajustes = await ConsultarAjustes();
            var sabores = await carrito.SaboresParaCajas().Include(p => p.Categorias).ToListAsync();
            return View(new CatalogoCajasVM(ajustes, sabores, true));
        }
        catch (SqlException ex)
        {
            logger.LogWarning("No se pudo comprobar la disponibilidad de cajas ({Codigo}).", ex.Number);
            return View(new CatalogoCajasVM(new(), [], false));
        }
    }

    public async Task<IActionResult> Recojo()
    {
        try
        {
            return View(await ConsultarAjustes());
        }
        catch (SqlException ex)
        {
            logger.LogWarning("Mostrando los ajustes iniciales por falta de SQL Server ({Codigo}).", ex.Number);
            return View(new AjustesTienda());
        }
    }

    private async Task<IActionResult> MostrarCatalogo(string? categoria, bool soloColeccion, bool completo)
    {
        PortadaVM portada;
        try
        {
            var categorias = await db.categorias.AsNoTracking().Where(c => c.Activa)
                .Select(c => c.Nombre_Categoria).Distinct().OrderBy(nombre => nombre).ToListAsync();
            var elegida = ResolverCategoria(categorias, categoria);
            var productos = db.productos.AsNoTracking().Include(p => p.Categorias).Where(p => p.Activo && p.Categorias.Activa);
            if (elegida != null)
                productos = productos.Where(p => p.Categorias.Nombre_Categoria == elegida);
            portada = new PortadaVM(await productos.OrderBy(p => p.Id_Producto).ToListAsync(), categorias,
                await ConsultarAjustes(), elegida, true);
        }
        catch (SqlException ex)
        {
            logger.LogWarning("Catálogo de consulta activo por falta de SQL Server ({Codigo}).", ex.Number);
            string[] categorias = [CatalogoMarca.Licores, CatalogoMarca.Cremas];
            var elegida = ResolverCategoria(categorias, categoria);
            var catalogo = CatalogoMarca.Productos().Where(p => elegida == null || p.Categoria == elegida).ToList();
            portada = new PortadaVM(catalogo, categorias, new(), elegida, false);
        }
        ViewData["Catalogo"] = completo;
        return soloColeccion ? PartialView("_Coleccion", portada) : View(completo ? "Coleccion" : "Index", portada);
    }

    private static string? ResolverCategoria(IEnumerable<string> categorias, string? solicitada) =>
        categorias.FirstOrDefault(categoria => string.Equals(categoria, solicitada?.Trim(), StringComparison.OrdinalIgnoreCase));

    private async Task<AjustesTienda> ConsultarAjustes() =>
        await db.Ajustes.AsNoTracking().SingleOrDefaultAsync(a => a.Id == AjustesTienda.IdTienda) ?? new();

    public IActionResult Privacy() => View();

    public IActionResult Estado(int codigo)
    {
        ViewData["Codigo"] = codigo;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
