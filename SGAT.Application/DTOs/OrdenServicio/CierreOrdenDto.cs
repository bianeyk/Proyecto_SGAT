namespace SGAT.Application.DTOs.OrdenServicio;

public sealed record OrdenActivaDto(string Codigo, bool Entregada);

public sealed record FacturaCierreDto(string Numero, decimal Saldo, bool Pagada);

// Lo que la base sabe de las obligaciones de una orden. No incluye facturas anuladas.
public sealed record DatosCierreOrdenDto(
    bool TieneReservas, bool CubiertaPorGarantia, IReadOnlyList<FacturaCierreDto> Facturas,
    decimal PagadoSinFactura = 0, bool ConCredito = false)
{
    // Con factura, la deuda está en ella. Sin factura, es el valor de la orden menos sus pagos.
    public decimal Saldo(decimal valor) => Facturas.Count > 0
        ? Facturas.Sum(f => f.Saldo)
        : CubiertaPorGarantia ? 0 : Math.Max(0, valor - PagadoSinFactura);
}
