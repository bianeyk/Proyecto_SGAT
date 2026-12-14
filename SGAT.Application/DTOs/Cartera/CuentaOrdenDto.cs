using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.DTOs.Cartera;

// Lo que debe una orden. Con factura vigente, el saldo y los pagos nuevos están en ella.
public sealed record CuentaOrdenDto
{
    public int IdOrdenServicio { get; init; }
    public string Codigo { get; init; } = "";
    public int IdCliente { get; init; }
    public string Cliente { get; init; } = "";
    public DateTime FechaIngreso { get; init; }
    public DateTime? FechaEntrega { get; init; }
    public bool Cerrada { get; init; }
    public decimal Valor { get; init; }
    public CreditoOrdenDto? Credito { get; init; }
    public IReadOnlyList<PagoFacturaDto> Pagos { get; init; } = [];
    public IReadOnlyList<EventoCarteraDto> Eventos { get; init; } = [];

    public decimal Saldo { get; init; }
    public int? IdFactura { get; init; }
    public string? NumeroFactura { get; init; }
    public int DiasMora { get; init; }
    // Null si se puede cobrar. Si no, explica por qué.
    public string? Impedimento { get; init; }

    public decimal Pagado => Pagos.Sum(p => p.Abono);
    public bool AdmitePago => Impedimento is null && IdFactura is null && Saldo > 0;
    public bool AdmiteCredito => Impedimento is null && Credito is null && Saldo > 0 && !Cerrada;
    public bool AdmiteRetirarCredito => Credito is not null && FechaEntrega is null;
    public bool AdmiteCambiarVencimiento => Credito is not null && Saldo > 0;
    public DateTime? Liquidada => Saldo == 0 && Pagos.Count > 0 ? Pagos.Max(p => p.Fecha) : null;
}
