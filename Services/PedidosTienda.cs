using ChachaWilka.Data;
using ChachaWilka.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ChachaWilka.Services;

public sealed class PedidosTienda(AppDbContext db, CarritoTienda carrito, TimeProvider reloj, IOptions<OpcionesReserva> reserva)
{
    private const int ActorSistema = 0;

    public async Task<int?> ConfirmadoAsync(int actorId, Guid clave) => await db.pedidos.AsNoTracking()
        .Where(p => p.Id_Usuario == actorId && p.ClaveConfirmacion == clave)
        .Select(p => (int?)p.Id_Pedido).SingleOrDefaultAsync();

    public async Task<int> CrearAsync(SeleccionCarrito seleccion, int clienteId, decimal totalVisto)
    {
        if (await ConfirmadoAsync(clienteId, seleccion.Confirmacion) is { } anterior)
            return anterior;

        await using var transaccion = await db.Database.BeginTransactionAsync();
        try
        {
            if (!await db.usuarios.AnyAsync(u => u.Id_Usuario == clienteId && u.Activo && u.MayorDeEdad && u.Consentimiento != null))
                throw new ReglaTiendaException("Tu cuenta necesita validar la mayoría de edad y el consentimiento.");
            var destino = await db.Ajustes.AsNoTracking().Where(a => a.Id == AjustesTienda.IdTienda)
                .Select(a => new { a.Yape, a.TitularYape }).SingleOrDefaultAsync();
            if (destino is null || string.IsNullOrWhiteSpace(destino.Yape))
                throw new ReglaTiendaException("La tienda aún no tiene un número de Yape configurado.");

            var cotizacion = await carrito.CalcularAsync(seleccion, seguimiento: true);
            if (cotizacion.Lineas.Count == 0 || cotizacion.Errores.Count > 0)
                throw new ReglaTiendaException(cotizacion.Errores.FirstOrDefault() ?? "Tu cesta está vacía.");
            if (cotizacion.Total != totalVisto)
                throw new ReglaTiendaException("El precio cambió. Revisa el total actualizado antes de confirmar.");

            var ahora = reloj.GetUtcNow();
            var pedido = new Pedido
            {
                Id_Usuario = clienteId, Fecha = DateOnly.FromDateTime(RelojTienda.EnLima(ahora).DateTime), Total = cotizacion.Total,
                Situacion = EstadoPedido.PendientePago, ClaveConfirmacion = seleccion.Confirmacion,
                Creado = ahora, ReservaHasta = ahora.AddMinutes(reserva.Value.Minutos),
                YapeDestino = destino.Yape, TitularYapeDestino = destino.TitularYape,
                Codigo = "CW-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
                DetallePedidos = cotizacion.Lineas.Select(l => new DetallePedido
                {
                    Id_Producto = l.Producto.Id_Producto, NombreHistorico = l.Producto.Nombre, GrupoCombo = l.Combo,
                    Cantidad = l.Cantidad, Precio = l.Precio, Subtotal = l.Subtotal
                }).ToList()
            };
            Evento(pedido, clienteId, "Pedido creado. Unidades reservadas.");
            db.pedidos.Add(pedido);
            foreach (var grupo in cotizacion.Lineas.GroupBy(l => l.Producto))
                grupo.Key.Reservado += grupo.Sum(l => l.Cantidad);

            await db.SaveChangesAsync();
            foreach (var grupo in cotizacion.Lineas.GroupBy(l => l.Producto))
                Movimiento(grupo.Key.Id_Producto, pedido.Id_Pedido, clienteId, 0, grupo.Sum(l => l.Cantidad), "Reserva por pedido");

            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return pedido.Id_Pedido;
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ex.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            await transaccion.RollbackAsync();
            db.ChangeTracker.Clear();
            if (await ConfirmadoAsync(clienteId, seleccion.Confirmacion) is { } repetido)
                return repetido;
            throw new ReglaTiendaException("Cambió la disponibilidad. Vuelve a revisar tu cesta.");
        }
    }

    public async Task PresentarPagoAsync(int id, int clienteId, string? referencia, DateOnly fecha, decimal monto, byte[]? archivo, string? tipo)
    {
        var pedido = await db.pedidos.SingleOrDefaultAsync(p => p.Id_Pedido == id && p.Id_Usuario == clienteId)
            ?? throw new KeyNotFoundException();
        if (pedido.Situacion == EstadoPedido.Vencido ||
            (pedido.Situacion == EstadoPedido.PendientePago && pedido.ReservaHasta <= reloj.GetUtcNow()))
            throw new ReglaTiendaException("Venció el plazo para enviar el comprobante. Si ya hiciste el pago, contacta al local.");
        if (pedido.Situacion != EstadoPedido.PendientePago)
            throw new ReglaTiendaException("El pedido no admite otro pago en este momento.");

        referencia = string.IsNullOrWhiteSpace(referencia) ? null : referencia.Trim().ToUpperInvariant();
        if (referencia is null && archivo is null)
            throw new ReglaTiendaException("Ingresa el código de operación o adjunta el comprobante.");
        if (fecha < pedido.Fecha || fecha > DateOnly.FromDateTime(RelojTienda.EnLima(reloj.GetUtcNow()).DateTime))
            throw new ReglaTiendaException("La fecha del pago debe estar entre la fecha del pedido y hoy.");
        if (referencia is not null && await db.pagos.AnyAsync(p => p.Referencia == referencia))
            throw new ReglaTiendaException("Ese código de operación ya está registrado.");

        if (pedido.ReservaHasta <= reloj.GetUtcNow())
            throw new ReglaTiendaException("Venció el plazo para enviar el comprobante. Si ya hiciste el pago, contacta al local.");

        db.pagos.Add(new Pago
        {
            Id_Pedido = id, Id_Usuario = clienteId, Monto = monto, FechaPago = fecha,
            MetodoPago = "Yape", Referencia = referencia, TipoArchivo = tipo, Evidencia = archivo,
            Situacion = EstadoPago.PendienteRevision
        });
        pedido.Situacion = EstadoPedido.EnRevision;
        Evento(pedido, clienteId, "Pago enviado a revisión.");
        await GuardarAsync();
    }

    public async Task RevisarPagoAsync(int id, int pagoId, int actorId, bool aprobar, string? motivo)
    {
        var pedido = await db.pedidos.SingleOrDefaultAsync(p => p.Id_Pedido == id) ?? throw new KeyNotFoundException();
        var pago = await db.pagos.SingleOrDefaultAsync(p => p.Id_Pago == pagoId && p.Id_Pedido == id) ?? throw new KeyNotFoundException();
        if (pedido.Situacion != EstadoPedido.EnRevision || pago.Situacion != EstadoPago.PendienteRevision)
            throw new ReglaTiendaException("Este pago ya fue atendido.");
        if (aprobar && pago.Monto != pedido.Total)
            throw new ReglaTiendaException("El importe informado no coincide con el pedido. Recházalo e indica el motivo.");
        if (!aprobar && string.IsNullOrWhiteSpace(motivo))
            throw new ReglaTiendaException("Indica por qué se rechazó el pago.");

        pago.Situacion = aprobar ? EstadoPago.Verificado : EstadoPago.Rechazado;
        pago.EstadoPago = aprobar;
        pago.Motivo = aprobar ? null : motivo?.Trim();
        pago.RevisorId = actorId;
        pago.Revisado = DateTimeOffset.UtcNow;
        pedido.Situacion = aprobar ? EstadoPedido.Confirmado : EstadoPedido.PendientePago;
        if (!aprobar)
            pedido.ReservaHasta = reloj.GetUtcNow().AddMinutes(reserva.Value.Minutos);
        Evento(pedido, actorId, aprobar ? "Pago verificado en Yape." : "Pago rechazado. Puedes enviar un nuevo comprobante.");
        await GuardarAsync();
    }

    internal async Task VencerReservaAsync(int id, DateTimeOffset ahora, CancellationToken token)
    {
        var pedido = await db.pedidos.Include(p => p.DetallePedidos).ThenInclude(l => l.Productos)
            .SingleOrDefaultAsync(p => p.Id_Pedido == id && p.Situacion == EstadoPedido.PendientePago &&
                p.ReservaHasta <= ahora && !p.Pagos.Any(pago =>
                    pago.Situacion == EstadoPago.PendienteRevision || pago.Situacion == EstadoPago.Verificado), token);
        if (pedido is null)
            return;

        LiberarReserva(pedido, ActorSistema, retirar: false, "Liberación por vencimiento de la reserva");
        pedido.Situacion = EstadoPedido.Vencido;
        Evento(pedido, ActorSistema, "Venció el plazo para enviar el comprobante. Se liberaron las unidades reservadas.");

        // SQL Server guarda el estado, el inventario y el historial en la misma transacción.
        // Las versiones de fila hacen fallar la operación si otra solicitud registró el pago o modificó el stock.
        await db.SaveChangesAsync(token);
    }

    public async Task CambiarEstadoAsync(int id, int actorId, EstadoPedido destino, bool identidadVerificada, string? motivo)
    {
        var pedido = await db.pedidos.Include(p => p.DetallePedidos).ThenInclude(l => l.Productos)
            .SingleOrDefaultAsync(p => p.Id_Pedido == id) ?? throw new KeyNotFoundException();
        var origen = pedido.Situacion;
        var permitido = (origen, destino) switch
        {
            (EstadoPedido.Confirmado, EstadoPedido.EnPreparacion) => true,
            (EstadoPedido.EnPreparacion, EstadoPedido.ListoRecojo) => true,
            (EstadoPedido.ListoRecojo, EstadoPedido.Retirado) => identidadVerificada,
            (EstadoPedido.PendientePago or EstadoPedido.EnRevision, EstadoPedido.Cancelado) => !string.IsNullOrWhiteSpace(motivo),
            _ => false
        };
        if (!permitido)
            throw new ReglaTiendaException("No se puede aplicar ese cambio. Para el recojo confirma la identidad y mayoría de edad. Para cancelar indica el motivo.");

        if (destino is EstadoPedido.Retirado or EstadoPedido.Cancelado)
        {
            var retiro = destino == EstadoPedido.Retirado;
            LiberarReserva(pedido, actorId, retiro, retiro ? "Recojo" : "Liberación por cancelación");
            if (retiro)
            {
                pedido.Retirado = DateTimeOffset.UtcNow;
                pedido.Estado = true;
            }
            else
            {
                var pendientes = await db.pagos.Where(p => p.Id_Pedido == id && p.Situacion == EstadoPago.PendienteRevision).ToListAsync();
                foreach (var pago in pendientes)
                {
                    pago.Situacion = EstadoPago.Rechazado;
                    pago.RevisorId = actorId;
                    pago.Revisado = DateTimeOffset.UtcNow;
                    pago.Motivo = "Pedido cancelado por el personal.";
                }
            }
        }

        pedido.Situacion = destino;
        Evento(pedido, actorId, destino == EstadoPedido.Cancelado ? "Pedido cancelado. " + motivo!.Trim() : destino.Etiqueta());
        await GuardarAsync();
    }

    private void LiberarReserva(Pedido pedido, int actorId, bool retirar, string motivo)
    {
        foreach (var grupo in pedido.DetallePedidos.GroupBy(l => l.Productos))
        {
            var unidades = grupo.Sum(l => l.Cantidad);
            var producto = grupo.Key;
            if (producto.Reservado < unidades || (retirar && producto.Stock < unidades))
                throw new ReglaTiendaException("El saldo reservado no coincide con el pedido. Revisa el inventario.");
            producto.Reservado -= unidades;
            if (retirar)
                producto.Stock -= unidades;
            Movimiento(producto.Id_Producto, pedido.Id_Pedido, actorId, retirar ? -unidades : 0, -unidades, motivo);
        }
    }

    public void Movimiento(int producto, int? pedido, int actor, int existencia, int reserva, string motivo) => db.Movimientos.Add(new()
    {
        ProductoId = producto, PedidoId = pedido, ActorId = actor, ExistenciaDelta = existencia, ReservaDelta = reserva, Motivo = motivo
    });

    private static void Evento(Pedido pedido, int actor, string descripcion) =>
        pedido.Historial.Add(new EventoPedido { ActorId = actor, Descripcion = descripcion });

    private async Task GuardarAsync()
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReglaTiendaException("La información cambió mientras se procesaba. Actualiza la página y vuelve a revisar.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ReglaTiendaException("La operación ya fue registrada. Revisa el pedido antes de volver a enviarla.");
        }
    }
}
