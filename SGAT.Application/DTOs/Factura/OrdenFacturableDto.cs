using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Factura;

// Orden terminada que todavía no tiene una factura vigente.
public sealed record OrdenFacturableDto(int IdOrdenServicio, string Codigo, int IdCliente, string Equipo, decimal CostoTotal);

public sealed record FacturaGuardadaDto(int? IdOrdenServicio, bool Anulada, int Pagos, int Garantias);

// La factura como se leyó, para comprobar al guardar que nadie la cambió, la entregó ni le registró un pago.
public sealed record FacturaLeidaDto(int IdFactura, int IdCliente, int Pagos, int Garantias);

// Lo que decide si una factura puede quedar vinculada a una orden.
public sealed record SituacionOrdenFacturaDto(
    string Codigo, int? IdCliente, bool EsGarantia, int IdEstadoServicio, EstadoOrden Progreso, bool Cerrada,
    bool CubiertaPorGarantia, int? IdFacturaVigente, string? NumeroFacturaVigente, DateTime? FechaEntrega);
