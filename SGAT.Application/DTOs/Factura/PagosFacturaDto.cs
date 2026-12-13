using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Factura;

// SaldoVisto es el saldo que la persona tenía en pantalla: si cambió, el pago no se aplica.
public sealed record RegistrarPagoDto(
    int IdFactura, decimal Abono, DateTime Fecha, string Metodo, string? Referencia, string? Observacion, decimal SaldoVisto);

public sealed record PagoFacturaDto(
    int IdPagoCartera, DateTime Fecha, decimal Abono, string Metodo, string? Referencia, string? Observacion,
    DateTime FechaRegistro, string? RegistradoPor);

public sealed record PagosFacturaDto
{
    public int IdFactura { get; init; }
    public string Numero { get; init; } = "";
    public string Cliente { get; init; } = "";
    public EstadoFacturaEnum Estado { get; init; }
    public DateTime FechaFactura { get; init; }
    public int? IdOrdenServicio { get; init; }
    public string? CodigoOrden { get; init; }
    public decimal Total { get; init; }
    public decimal Saldo { get; init; }
    public string? EstadoFactus { get; init; }
    public IReadOnlyList<PagoFacturaDto> Pagos { get; init; } = [];

    // Lo que se descontó al crear la factura. No quedó como pago, así que no tiene fecha ni responsable.
    public decimal AbonoInicial => Total - Saldo - Pagos.Sum(p => p.Abono);
    public bool AdmitePago => Estado == EstadoFacturaEnum.PENDIENTE && Saldo > 0;
}
