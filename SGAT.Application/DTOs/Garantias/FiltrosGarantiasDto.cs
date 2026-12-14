using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

public sealed record PaginaGarantiasDto(
    int Pagina = PaginaGarantiasDto.Minima, int Tamano = PaginaGarantiasDto.TamanoPredeterminado)
{
    public const int Minima = 1;
    public const int Maxima = 10_000;
    public const int TamanoPredeterminado = 25;
    public const int TamanoMaximo = 100;
}

public sealed record FiltroGarantiasProveedorDto(
    int? IdProveedor = null, int? IdProducto = null, int? IdLoteProducto = null,
    int? IdCliente = null, int? IdFactura = null, EstadoGarantiaProveedorEnum? Estado = null,
    Guid? ReferenciaEnvio = null, DateTime? DesdeDeteccion = null, DateTime? HastaDeteccionExclusiva = null,
    PaginaGarantiasDto? Pagina = null);

public sealed record FiltroGarantiasClienteDto(
    int? IdCliente = null, int? IdFactura = null, int? IdProducto = null,
    EstadoGarantiaEnum? Estado = null, PaginaGarantiasDto? Pagina = null, string? Serial = null, int? IdOrden = null);

public sealed record FiltroLotesGarantiasDto(
    int? IdProducto = null, int? IdProveedor = null, string? Serial = null,
    string? SerialFabricante = null, EstadoLoteProductoEnum? Estado = null,
    PaginaGarantiasDto? Pagina = null, bool SoloPropiasSinReclamo = false);

public sealed record FiltroMovimientosGarantiasDto(
    int? IdLoteProducto = null, int? IdProducto = null, int? IdProveedor = null,
    int? IdGarantiaProveedor = null, int? IdOrdenServicio = null, int? IdFacturaDetalle = null,
    Guid? IdOperacion = null, TipoMovimientoEnum? Tipo = null, DateTime? Desde = null, DateTime? HastaExclusiva = null,
    PaginaGarantiasDto? Pagina = null);

public sealed record FiltroAtencionesGarantiaDto(
    int IdGarantiaCliente, PaginaGarantiasDto? Pagina = null);
