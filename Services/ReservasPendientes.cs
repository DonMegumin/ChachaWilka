using ChachaWilka.Data;
using ChachaWilka.Models;
using Microsoft.EntityFrameworkCore;

namespace ChachaWilka.Services;

public sealed class OpcionesReserva
{
    public int Minutos { get; set; } = 60;
}

public sealed class ReservasPendientes(IServiceScopeFactory scopes, TimeProvider reloj, ILogger<ReservasPendientes> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var intervalo = new PeriodicTimer(TimeSpan.FromSeconds(30), reloj);
        do
        {
            try
            {
                await LiberarVencidasAsync(reloj.GetUtcNow(), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "No se pudieron consultar las reservas pendientes. Se reintentará en el próximo ciclo.");
            }
        }
        while (await intervalo.WaitForNextTickAsync(stoppingToken));
    }

    private async Task LiberarVencidasAsync(DateTimeOffset ahora, CancellationToken token)
    {
        var ultimo = 0;
        while (!token.IsCancellationRequested)
        {
            List<int> ids;
            await using (var scope = scopes.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                ids = await db.pedidos.AsNoTracking()
                    .Where(p => p.Id_Pedido > ultimo && p.Situacion == EstadoPedido.PendientePago && p.ReservaHasta <= ahora)
                    .OrderBy(p => p.Id_Pedido).Select(p => p.Id_Pedido).Take(50).ToListAsync(token);
            }
            if (ids.Count == 0)
                return;

            foreach (var id in ids)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<PedidosTienda>().VencerReservaAsync(id, ahora, token);
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "No se pudo liberar la reserva del pedido {PedidoId}. Se reintentará si sigue pendiente.", id);
                }
            }
            ultimo = ids[^1];
        }
    }
}
