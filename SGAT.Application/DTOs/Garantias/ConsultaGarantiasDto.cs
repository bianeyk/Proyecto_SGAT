using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

public sealed record GarantiaProveedorResumenDto(
    int IdGarantiaProveedor, int IdProveedor, string Proveedor, int IdLoteProducto,
    int IdProducto, string Producto, string? Serial, EstadoGarantiaProveedorEnum? Estado,
    OrigenGarantiaProveedorEnum? Origen, Guid? ReferenciaEnvio, DateTime? FechaDeteccion,
    DateTime? FechaEnvio, DateTime? FechaCierre, byte[]? Version = null);

public sealed record CostosGarantiaProveedorDto(
    decimal? CostoEnvio, decimal? CostoRetorno, decimal? ValorRecuperado, string? ReferenciaDocumento);

public sealed record GarantiaProveedorDetalleDto(
    GarantiaProveedorResumenDto Reclamo, int? Cantidad, int? IdGarantiaCliente, int? IdOrdenServicio,
    int? IdLoteProductoReemplazo, string? SerialReemplazo, TipoResolucionGarantiaProveedorEnum? TipoResolucion,
    DestinoFisicoGarantiaProveedorEnum? DestinoFisico, string? MotivoReclamo, string? Observacion,
    string? JustificacionDeteccionRetrospectiva, DateTime? FechaRegistro, DateTime? FechaRespuesta,
    DateTime? FechaRecepcion, DateTime? FechaDestinoEfectivo, DateTime? FechaUltimaModificacion,
    string? IdUsuarioRegistro, string? IdUsuarioEnvio, string? IdUsuarioCierre,
    CostosGarantiaProveedorDto Costos, byte[] Version, int? IdSolicitudGarantia = null);

public sealed record GarantiaClienteResumenDto(
    int IdGarantiaCliente, int IdCliente, int? IdFactura, int? IdFacturaDetalle, string Descripcion,
    int? IdLoteProducto, string? Serial, bool UnidadVerificada, DateTime FechaInicio, int GarantiaDias,
    DateTime FechaFinOriginal, EstadoGarantiaEnum Estado);

public sealed record GarantiaClienteDetalleDto(
    GarantiaClienteResumenDto Garantia, int? IdGarantiaClienteAnterior,
    int? IdOrdenServicioOrigen, int? IdOrdenServicioFacturada, string? Observaciones, string TipoFacturado,
    // Solo en las reconocidas con un documento externo, que no tienen factura ni orden.
    string? ReferenciaSoporte, int? IdEquipoSoporte);

public sealed record CostosAtencionGarantiaDto(
    decimal? CostoManoObraInterna, decimal? CostoServicioExterno, decimal? OtrosCostosGarantia);

public sealed record AtencionGarantiaResumenDto(
    int IdOrdenServicio, string Codigo, TipoAtencionOrdenServicioEnum? TipoAtencion,
    CoberturaGarantiaEnum? CoberturaGarantia, EstadoOrden EstadoOrden, DateTime FechaIngreso,
    DateTime? FechaCierre, DateTime? FechaEntrega, CostosAtencionGarantiaDto Costos);

public sealed record AtencionGarantiaDetalleDto(
    AtencionGarantiaResumenDto Atencion, int IdGarantiaCliente, int? IdEquipo,
    string? MotivoDecisionCobertura, string? IdUsuarioDecisionCobertura, DateTime? FechaDecisionCobertura,
    DateTime? FechaInicioSuspension, DateTime? FechaFinSuspension, byte[] Version);

public sealed record SuspensionGarantiaDto(
    DateTime Inicio, DateTime? Fin, CoberturaGarantiaEnum? Cobertura, int IdGarantiaCliente);

public sealed record CostoReclamoProveedorDto(
    int IdGarantiaProveedor, int IdProveedor, int IdLoteProducto, CostosGarantiaProveedorDto Costos);

public sealed record UnidadCostoGarantiaDto(int IdLote, long Cantidad);
public sealed record MovimientoCostoGarantiaDto(
    int? IdLote, TipoMovimientoEnum Tipo, int Cantidad, decimal? CostoUnitario, Guid? Operacion, int? Linea);
public sealed record EconomiaOrdenGarantiaDto(
    IReadOnlyList<UnidadCostoGarantiaDto> RepuestosEntregados, IReadOnlyList<int?> Reemplazos,
    IReadOnlyList<MovimientoCostoGarantiaDto> Movimientos, IReadOnlyList<CostosGarantiaProveedorDto> CostosProveedor);
