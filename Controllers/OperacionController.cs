using System.Security.Claims;
using ChachaWilka.Data;
using ChachaWilka.Models;
using ChachaWilka.Services;
using ChachaWilka.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChachaWilka.Controllers;

[Authorize(Roles = RolesTienda.Personal)]
public class OperacionController(AppDbContext db, PedidosTienda pedidos) : Controller
{
    private int Actor => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(EstadoPedido? estado, DateOnly? fecha, int pagina = 1)
    {
        const int tamano = 50;
        if (!ModelState.IsValid || pagina is < 1 or > 100000 || fecha is { Year: < 1900 or > 2100 })
        {
            TempData["Error"] = "Revisa la fecha, el estado y la página solicitada.";
            return RedirectToAction(nameof(Index));
        }
        var consulta = db.pedidos.AsNoTracking();
        if (estado != null)
            consulta = consulta.Where(p => p.Situacion == estado);
        if (fecha != null)
            consulta = consulta.Where(p => p.Fecha == fecha);
        ViewData["Estado"] = estado;
        ViewData["Fecha"] = fecha;
        ViewData["Pagina"] = pagina;
        ViewData["Consultas"] = await db.Consultas.AsNoTracking().Where(c => c.Respondida == null).OrderBy(c => c.Creada)
            .Take(20).Select(c => new { c.PedidoId, c.Pedido.Codigo }).Select(c => new KeyValuePair<int, string>(c.PedidoId, c.Codigo ?? "Pedido")).ToListAsync();
        var resultados = await consulta.OrderByDescending(p => p.Id_Pedido).Skip((pagina - 1) * tamano).Take(tamano + 1)
            .Select(p => new PedidoResumen(p.Id_Pedido, p.Codigo, p.Fecha, p.Total, p.Situacion, p.Usuarios.Nombre)).ToListAsync();
        ViewData["HaySiguiente"] = resultados.Count > tamano;
        return View(resultados.Take(tamano).ToList());
    }

    [HttpPost]
    public Task<IActionResult> Revisar(int id, int pago, bool aprobar, bool recepcionConfirmada, string? motivo) =>
        Cambiar(id, () =>
        {
            if (aprobar && !recepcionConfirmada)
                throw new ReglaTiendaException("Confirma que contrastaste el importe y la operación directamente en Yape.");
            return pedidos.RevisarPagoAsync(id, pago, Actor, aprobar, TextoMotivo(motivo));
        });

    [HttpPost]
    public Task<IActionResult> Avanzar(int id, EstadoPedido estado, bool identidadVerificada, string? motivo) =>
        Cambiar(id, () => pedidos.CambiarEstadoAsync(id, Actor, estado, identidadVerificada, TextoMotivo(motivo)));

    [HttpPost]
    public Task<IActionResult> Responder(int id, int consulta, string? respuesta) => Cambiar(id, async () =>
    {
        if (!ValidacionTienda.EsTexto(respuesta, 1000))
            throw new ReglaTiendaException("Escribe una respuesta de hasta 1000 caracteres.");
        var entrada = await db.Consultas.SingleOrDefaultAsync(c => c.Id == consulta && c.PedidoId == id)
            ?? throw new KeyNotFoundException();
        if (entrada.Respondida != null)
            throw new ReglaTiendaException("La consulta ya fue atendida.");
        entrada.Respuesta = respuesta!.Trim();
        entrada.Respondida = DateTimeOffset.UtcNow;
        entrada.ResponsableId = Actor;
        await db.SaveChangesAsync();
    });

    private static string? TextoMotivo(string? motivo)
    {
        if (!string.IsNullOrWhiteSpace(motivo) && !ValidacionTienda.EsTexto(motivo, 200))
            throw new ReglaTiendaException("Escribe un motivo válido de hasta 200 caracteres.");
        return motivo;
    }

    private async Task<IActionResult> Cambiar(int id, Func<Task> operacion)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisa los datos enviados e inténtalo de nuevo.";
            return RedirectToAction("Detalle", "Pedidos", new { id });
        }
        try
        {
            await operacion();
            TempData["Aviso"] = "Cambio registrado.";
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ReglaTiendaException ex) { TempData["Error"] = ex.Message; }
        catch (DbUpdateConcurrencyException) { TempData["Error"] = "Otro usuario actualizó la información. Revisa el estado actual."; }
        return RedirectToAction("Detalle", "Pedidos", new { id });
    }
}
