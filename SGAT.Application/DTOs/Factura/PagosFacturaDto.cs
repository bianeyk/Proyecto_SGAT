using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Factura;

// Id es la factura o la orden que se paga, según el servicio que lo recibe.
// SaldoVisto es el saldo que la persona tenía en pantalla: si cambió, el pago no se aplica.
public sealed record RegistrarPagoDto(
    int Id, decimal Abono, DateTime Fecha, string Metodo, string? Referencia, string? Observacion, decimal SaldoVisto);

// Lo que se recibe al crear la factura. Operacion identifica el formulario para no registrarlo dos veces.
public sealed record CobroInicialDto(decimal Abono, string Metodo, string? Referencia, string? Observacion, string Usuario, Guid? Operacion);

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
    public DateTime? FechaVencimiento { get; init; }
    public DateTime? FechaIngresoOrden { get; init; }
    public int DiasMora { get; init; }
    public IReadOnlyList<Cartera.EventoCarteraDto> Eventos { get; init; } = [];
    public string? EstadoFactus { get; init; }
    public IReadOnlyList<PagoFacturaDto> Pagos { get; init; } = [];

    // Facturas anteriores: lo que se descontó al crearlas no quedó como pago, así que no tiene fecha ni responsable.
    public decimal AbonoInicial => Total - Saldo - Pagos.Sum(p => p.Abono);
    public bool AdmitePago => Estado == EstadoFacturaEnum.PENDIENTE && Saldo > 0;
    // Con orden, el vencimiento es el de su crédito. Una electrónica ya lo lleva en su solicitud.
    public bool AdmiteCambiarVencimiento => AdmitePago && IdOrdenServicio is null && EstadoFactus is null;
    public DateTime? Liquidada => Saldo == 0 && AbonoInicial == 0 && Pagos.Count > 0 ? Pagos.Max(p => p.Fecha) : null;
    // Una orden puede haberse pagado antes de facturarla.
    public DateTime PrimerDiaDePago => FechaIngresoOrden is DateTime ingreso && ingreso < FechaFactura ? ingreso.Date : FechaFactura.Date;
}
