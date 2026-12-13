using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Inventario;

public enum AccionUnidad
{
    ReportarDefecto,
    IniciarRevision,
    Recuperar,
    DarDeBaja,
    AjustarSalida,
    Reincorporar
}

public enum OrigenIngreso
{
    Recuperacion,
    Retoma,
    Desarme
}

public sealed record UnidadInventarioDetalleDto
{
    public int IdLoteProducto { get; init; }
    public int IdProducto { get; init; }
    public string Producto { get; init; } = "";
    public string? Serial { get; init; }
    public string? SerialFabricante { get; init; }
    public bool EsIndividualizado { get; init; }
    public EstadoLoteProductoEnum? Estado { get; init; }
    public PropiedadLoteProductoEnum? Propiedad { get; init; }
    public CustodiaLoteProductoEnum? Custodia { get; init; }
    public DateTime FechaIngreso { get; init; }
    public DateTime? FinGarantiaProveedor { get; init; }
    public decimal Costo { get; init; }
    public int? IdCompra { get; init; }
    public string? Origen { get; init; }
    public byte[] Version { get; init; } = [];
    public bool ReclamoAbierto { get; init; }
    // Su compra se anuló: la unidad nunca entró de verdad y no puede volver.
    public bool CompraAnulada { get; init; }
    public RevisionUnidadDto? Revision { get; init; }
    public IReadOnlyList<MovimientoExistenciaDto> Movimientos { get; init; } = [];
}

// Iniciar la revisión no mueve cantidades: queda en Auditorias, no en los movimientos.
public sealed record RevisionUnidadDto(DateTime Fecha, string Usuario, string? Motivo, Guid? Operacion);

// Operacion identifica el formulario: enviarlo dos veces no repite el cambio.
public sealed record CambiarUnidadDto(int IdLoteProducto, AccionUnidad Accion, string Motivo, string Version, Guid Operacion);

// Cero solo si se confirma: un costo desconocido no es un costo cero.
public sealed record IngresoPropioDto(
    Guid Operacion, int IdProducto, OrigenIngreso Origen, int Cantidad, decimal CostoUnitario, bool ConfirmaCostoCero,
    IReadOnlyList<string?> SerialesFabricante, string Motivo);
