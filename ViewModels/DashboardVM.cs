using ChachaWilka.Models;

namespace ChachaWilka.ViewModels;

public sealed class DashboardVM
{
    public DateOnly Hoy { get; set; }
    public int PedidosHoy { get; set; }
    public int PagosPendientes { get; set; }
    public int PedidosPorRecojo { get; set; }
    public decimal CobradoHoy { get; set; }
    public List<Producto> ProductosBajos { get; set; } = [];
    public List<Pedido> PedidosRecientes { get; set; } = [];
}
