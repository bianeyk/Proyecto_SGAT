namespace SGAT.Application.DTOs.OrdenServicio;

public sealed record OrdenActivaDto(string Codigo, bool Entregada);

public sealed record FacturaCierreDto(string Numero, decimal Saldo, bool Pagada);

// Lo que la base sabe de las obligaciones de una orden. No incluye facturas anuladas.
public sealed record DatosCierreOrdenDto(
    bool TieneReservas, bool CubiertaPorGarantia, IReadOnlyList<FacturaCierreDto> Facturas);
