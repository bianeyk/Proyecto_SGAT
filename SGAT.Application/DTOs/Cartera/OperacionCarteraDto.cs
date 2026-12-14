namespace SGAT.Application.DTOs.Cartera;

// Una factura o una orden sin factura. Una orden facturada aparece una sola vez, con su factura.
public sealed record OperacionCarteraDto
{
    public int IdCliente { get; init; }
    public string Cliente { get; init; } = "";
    public int? IdFactura { get; init; }
    public string? NumeroFactura { get; init; }
    public int? IdOrdenServicio { get; init; }
    public string? CodigoOrden { get; init; }
    public DateTime Fecha { get; init; }
    public decimal Total { get; init; }
    public decimal Saldo { get; init; }
    public decimal PagosRegistrados { get; init; }
    public DateTime? UltimoPago { get; init; }
    public DateTime? Vencimiento { get; init; }
    // Falso mientras el equipo no se haya entregado ni tenga crédito: todavía no es una deuda.
    public bool Exigible { get; init; }
    public int DiasMora { get; init; }

    public bool EsOrden => IdOrdenServicio is not null;
    public decimal Pagado => Total - Saldo;
    // Abonos anteriores que bajaron el saldo sin quedar como pago. No tienen fecha ni responsable.
    public decimal SinRegistro => Pagado - PagosRegistrados;
    public DateTime? Liquidada => Saldo == 0 && SinRegistro == 0 ? UltimoPago : null;
}

public sealed record PagoClienteDto(
    DateTime Fecha, decimal Abono, string Metodo, string? Referencia, string? Observacion, DateTime FechaRegistro,
    string? RegistradoPor, int? IdFactura, string? NumeroFactura, int? IdOrdenServicio, string? CodigoOrden);

// Las deudas son sumas de los saldos de cada operación: no se guardan.
public sealed record DeudaClienteDto(
    int IdCliente, string Cliente, decimal PorOrdenes, decimal PorVentas, decimal EnMora, int DiasMora, DateTime? ProximoVencimiento)
{
    public decimal Total => PorOrdenes + PorVentas;
}

public sealed record CarteraDto(
    IReadOnlyList<DeudaClienteDto> Clientes, int TotalClientes, decimal PorOrdenes, decimal PorVentas, decimal EnMora,
    IReadOnlyList<OperacionCarteraDto> SinFactura)
{
    public decimal Total => PorOrdenes + PorVentas;
}

public sealed record CarteraClienteDto(
    int IdCliente, string Cliente, IReadOnlyList<OperacionCarteraDto> Operaciones, IReadOnlyList<PagoClienteDto> Pagos)
{
    public decimal PorOrdenes => Operaciones.Where(o => o.Exigible && o.EsOrden).Sum(o => o.Saldo);
    public decimal PorVentas => Operaciones.Where(o => o.Exigible && !o.EsOrden).Sum(o => o.Saldo);
    public decimal Deuda => PorOrdenes + PorVentas;
    public decimal PorEntregar => Operaciones.Where(o => !o.Exigible).Sum(o => o.Saldo);
    public decimal Pagado => Operaciones.Sum(o => o.Pagado);
    public decimal EnMora => Operaciones.Where(o => o.DiasMora > 0).Sum(o => o.Saldo);
}
