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
    int IdCompra, DateTime Fecha, string Proveedor, string? Documento, int Unidades, decimal Total, bool Anulada);

// La compra anulada se conserva con sus datos. Sus unidades salen del inventario.
public sealed record AnularCompraDto(int IdCompra, Guid Operacion, string Motivo);

public sealed record AnulacionCompraDto(DateTime Fecha, string Usuario, string? Motivo, Guid? Operacion);

public sealed record OpcionCompraDto(int Id, string Nombre);

public sealed record CompraDetalleDto
{
    public int IdCompra { get; init; }
    public int IdProveedor { get; init; }
    public string Proveedor { get; init; } = "";
    public string? Documento { get; init; }
    public DateTime Fecha { get; init; }
    public decimal Total { get; init; }
    public string? Observaciones { get; init; }
    public string RegistradaPor { get; init; } = "";
    public DateTime? FechaRegistro { get; init; }
    public AnulacionCompraDto? Anulacion { get; init; }
    public bool ReclamoAbierto { get; init; }
    public IReadOnlyList<LineaCompraDetalleDto> Lineas { get; init; } = [];

    // Solo mientras todo siga en el local y sin comprometer. Si algo ya salió, la compra no se puede dar por no hecha.
    public bool AdmiteAnulacion => Anulacion is null && !ReclamoAbierto
        && Lineas.Any(l => l.Unidades.Count > 0) && Lineas.All(l => l.Unidades.All(u => u.Estado == EstadoLoteProductoEnum.DISPONIBLE));
}

public sealed record LineaCompraDetalleDto(
    int IdProducto, string Producto, int Cantidad, decimal CostoUnitario, decimal Subtotal, IReadOnlyList<UnidadCompraDto> Unidades);

public sealed record UnidadCompraDto(
    int IdLoteProducto, string? Serial, string? SerialFabricante, EstadoLoteProductoEnum? Estado, DateTime FechaIngreso, DateTime? FinGarantia);
