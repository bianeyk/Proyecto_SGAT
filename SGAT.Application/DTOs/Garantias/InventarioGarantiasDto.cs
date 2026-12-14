using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

public sealed record LoteGarantiasDto(
    int IdLoteProducto, int IdProducto, string Producto, int? IdCompraDetalle, int? IdProveedor,
    string NumeroLote, string? Serial, string? SerialFabricante, bool EsIndividualizado,
    EstadoLoteProductoEnum? Estado, PropiedadLoteProductoEnum? Propiedad, CustodiaLoteProductoEnum? Custodia,
    int CantidadInicial, int CantidadDisponible, decimal CostoUnitario, DateTime FechaIngreso,
    int GarantiaProveedorDias, DateTime? FechaFinGarantiaProveedor, byte[] Version);

public sealed record MovimientoGarantiasDto(
    int IdMovimientoInventario, int IdProducto, int? IdProveedor, int? IdLoteProducto, string? Serial,
    int? IdGarantiaProveedor, int? IdOrdenServicio, int? IdFacturaDetalle, TipoMovimientoEnum Tipo,
    int Cantidad, int? StockAnterior, int? StockNuevo, decimal? CostoUnitarioAplicado,
    Guid? IdOperacion, int? NumeroLinea, string? IdUsuario, DateTime Fecha, string? Observacion);
