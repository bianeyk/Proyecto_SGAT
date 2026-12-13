using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Web.ViewModels.Garantias;

public sealed class FiltroGarantiasViewModel
{
    [Range(1, int.MaxValue)] public int? IdCliente { get; set; }
    [Range(1, int.MaxValue)] public int? IdFactura { get; set; }
    [Range(1, int.MaxValue)] public int? IdProducto { get; set; }
    [Range(1, int.MaxValue)] public int? IdProveedor { get; set; }
    [StringLength(150)] public string? Serial { get; set; }
    [StringLength(150)] public string? SerialFabricante { get; set; }
    [EnumDataType(typeof(EstadoGarantiaProveedorEnum))] public EstadoGarantiaProveedorEnum? Estado { get; set; }
    [EnumDataType(typeof(EstadoLoteProductoEnum))] public EstadoLoteProductoEnum? EstadoUnidad { get; set; }
    [Range(PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima)]
    public int Pagina { get; set; } = PaginaGarantiasDto.Minima;
    public PaginacionGarantiasViewModel Paginacion(int total) => new(Pagina, total, new()
    {
        ["idCliente"] = IdCliente?.ToString(), ["idFactura"] = IdFactura?.ToString(), ["idProducto"] = IdProducto?.ToString(),
        ["idProveedor"] = IdProveedor?.ToString(), ["serial"] = Serial, ["serialFabricante"] = SerialFabricante,
        ["estado"] = Estado?.ToString(), ["estadoUnidad"] = EstadoUnidad?.ToString()
    });
}

public sealed record PaginacionGarantiasViewModel(int Pagina, int Total, Dictionary<string, string?> Ruta)
{
    public int TotalPaginas => Math.Clamp((int)Math.Ceiling(Total / (double)PaginaGarantiasDto.TamanoPredeterminado),
        PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
}

public sealed record ListadoGarantiasViewModel<T>(FiltroGarantiasViewModel Filtro, PagedResult<T> Resultado);
public sealed record DetalleProveedorViewModel(GarantiaProveedorDetalleDto Detalle, VigenciaGarantiaDto Vigencia,
    bool EsEnvioAgrupado, IReadOnlyList<DestinoFisicoGarantiaProveedorEnum> Destinos, PropiedadLoteProductoEnum? Propiedad,
    IReadOnlyList<EventoGarantiaDto> Eventos, IReadOnlyList<LoteGarantiasDto> Reemplazos)
{
    public bool Compensada => DestinosProveedor.Compensada(
        Detalle.TipoResolucion, Detalle.IdLoteProductoReemplazo, Detalle.Costos.ValorRecuperado);

    public bool PorRecuperar => !Compensada && Detalle.Costos.ValorRecuperado is null or 0 && Detalle.TipoResolucion is
        TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO or TipoResolucionGarantiaProveedorEnum.NOTA_CREDITO
        or TipoResolucionGarantiaProveedorEnum.DEVOLUCION_DINERO;

    public bool OfreceBaja => Destinos.Any(d => DestinosProveedor.EsBaja(d, Compensada));
}
public sealed record DetalleUnidadGarantiaViewModel(LoteGarantiasDto Lote, PagedResult<MovimientoGarantiasDto> Movimientos,
    PaginacionGarantiasViewModel Paginacion);
public sealed record DetalleAtencionGarantiaViewModel(AtencionGarantiaDetalleDto Orden, decimal? NetoDocumentado);
public sealed record DetalleClienteGarantiaViewModel(DetalleCoberturaDto Detalle, PaginacionGarantiasViewModel Paginacion);

public sealed record GrupoEnvioGarantiasViewModel(int IdProveedor, Guid Operacion,
    IReadOnlyList<GarantiaProveedorResumenDto> Reclamos);
public sealed record TransporteGrupoGarantiasViewModel(Guid Referencia, IReadOnlyList<GarantiaProveedorResumenDto> Reclamos);

public static class GarantiaProveedorTexto
{
    public static string Texto(this LoteGarantiasDto unidad)
        => unidad.Serial + (unidad.SerialFabricante is { } fabrica ? $" · fábrica {fabrica}" : "")
            + (unidad.Estado == EstadoLoteProductoEnum.EN_REVISION ? " · en revisión" : "");
}

public sealed class SeleccionEnvioGarantiasViewModel
{
    [Range(1, int.MaxValue)] public int IdProveedor { get; init; }
    public Guid Operacion { get; init; }
    [Required] public DateTime? FechaEnvio { get; init; }
    [Required, MinLength(1), MaxLength(100)] public int[] Seleccionados { get; init; } = [];
    public Dictionary<int, byte[]> Versiones { get; init; } = [];
}
