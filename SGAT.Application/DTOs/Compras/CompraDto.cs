using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Compras;

// Operacion identifica el formulario: enviarlo dos veces devuelve la misma compra.
public sealed record RegistrarCompraDto(
    Guid Operacion, int IdProveedor, string Documento, DateTime FechaCompra, DateTime FechaLlegada,
    string? Observaciones, IReadOnlyList<LineaCompraDto> Lineas);

public sealed record LineaCompraDto(
    int IdProducto, int Cantidad, decimal CostoUnitario, int GarantiaDias, IReadOnlyList<string?> SerialesFabricante);

public sealed record FiltroComprasDto(int? IdProveedor, string? Documento, DateTime? Desde, DateTime? Hasta, int Pagina);

public sealed record CompraResumenDto(
    int IdCompra, DateTime Fecha, string Proveedor, string? Documento, int Unidades, decimal Total);

public sealed record OpcionCompraDto(int Id, string Nombre);

public sealed record CompraDetalleDto
{
    public int IdCompra { get; init; }
    public string Proveedor { get; init; } = "";
    public string? Documento { get; init; }
    public DateTime Fecha { get; init; }
    public decimal Total { get; init; }
    public string? Observaciones { get; init; }
    public string RegistradaPor { get; init; } = "";
    public DateTime? FechaRegistro { get; init; }
    public IReadOnlyList<LineaCompraDetalleDto> Lineas { get; init; } = [];
}

public sealed record LineaCompraDetalleDto(
    int IdProducto, string Producto, int Cantidad, decimal CostoUnitario, decimal Subtotal, IReadOnlyList<UnidadCompraDto> Unidades);

public sealed record UnidadCompraDto(
    string? Serial, string? SerialFabricante, EstadoLoteProductoEnum? Estado, DateTime FechaIngreso, DateTime? FinGarantia);
