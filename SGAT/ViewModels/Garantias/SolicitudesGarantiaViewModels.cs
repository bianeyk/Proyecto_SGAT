using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Services.Garantias;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Web.ViewModels.Garantias;

public sealed class FiltroSolicitudesViewModel
{
    [StringLength(40)] public string? Codigo { get; set; }
    [StringLength(150)] public string? Cliente { get; set; }
    [Range(1, int.MaxValue)] public int? IdFactura { get; set; }
    [StringLength(150)] public string? Serial { get; set; }
    [EnumDataType(typeof(EstadoSolicitudGarantiaEnum))] public EstadoSolicitudGarantiaEnum? Estado { get; set; }
    [StringLength(450)] public string? IdTecnico { get; set; }
    [Range(typeof(DateTime), "2000-01-01", "2100-12-31", ParseLimitsInInvariantCulture = true)] public DateTime? Desde { get; set; }
    [Range(typeof(DateTime), "2000-01-01", "2100-12-31", ParseLimitsInInvariantCulture = true)] public DateTime? Hasta { get; set; }
    [Range(PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima)] public int Pagina { get; set; } = PaginaGarantiasDto.Minima;

    public PaginacionGarantiasViewModel Paginacion(int total) => new(Pagina, total, new()
    {
        ["codigo"] = Codigo, ["cliente"] = Cliente, ["idFactura"] = IdFactura?.ToString(), ["serial"] = Serial,
        ["estado"] = Estado?.ToString(), ["idTecnico"] = IdTecnico,
        ["desde"] = Desde?.ToString("yyyy-MM-dd"), ["hasta"] = Hasta?.ToString("yyyy-MM-dd")
    });
}

public sealed record ListadoSolicitudesViewModel(FiltroSolicitudesViewModel Filtro,
    PagedResult<SolicitudGarantiaResumenDto> Resultado, IReadOnlyList<TecnicoGarantiaDto> Tecnicos);
public sealed record OrigenReclamacionViewModel(string? Texto, OrigenReclamacionDto? Resultado);
public sealed record DetalleSolicitudViewModel(FichaSolicitudDto Ficha,
    IReadOnlyList<TecnicoGarantiaDto> Tecnicos, IReadOnlyList<LoteGarantiasDto> Reemplazos,
    LoteGarantiasDto? Original, SustitucionGarantiaDto? Sustitucion, ReconocimientoDto? PorReconocer, IReadOnlyList<DeudaGarantiaDto> Deuda)
{
    // De baja no hay nada que recibir: se la quedó el proveedor. Ya recibida, su dueño pudo cambiar otra vez.
    public bool AdmiteRecibirOriginal => Original is { Propiedad: PropiedadLoteProductoEnum.DEL_CLIENTE, Estado: not EstadoLoteProductoEnum.BAJA }
        && Sustitucion is not { Recibida: true };
}
public sealed record GarantiasAsignadasViewModel(EstadoSolicitudGarantiaEnum? Estado,
    PagedResult<SolicitudGarantiaResumenDto> Resultado, PaginacionGarantiasViewModel Paginacion);

public static class SolicitudGarantiaTexto
{
    public static string Texto(this EstadoSolicitudGarantiaEnum estado) => estado switch
    {
        EstadoSolicitudGarantiaEnum.RECIBIDA => "Recibida",
        EstadoSolicitudGarantiaEnum.EN_EVALUACION => "En evaluación",
        EstadoSolicitudGarantiaEnum.EN_GESTION => "En gestión",
        EstadoSolicitudGarantiaEnum.LISTA_ENTREGA => "Lista para entregar",
        EstadoSolicitudGarantiaEnum.CERRADA => "Cerrada",
        _ => estado.ToString()
    };

    public static string Texto(this CoberturaGarantiaEnum decision) => decision switch
    {
        CoberturaGarantiaEnum.PENDIENTE => "Sin decidir",
        CoberturaGarantiaEnum.APROBADA => "Aprobada",
        CoberturaGarantiaEnum.RECHAZADA => "Rechazada",
        _ => decision.ToString()
    };

    // Entregada, pero con la orden vinculada sin cerrar.
    public static string EstadoTexto(this SolicitudGarantiaResumenDto s)
        => s is { FechaEntrega: not null, FechaCierre: null } ? "Entregada, falta el cierre" : s.Estado.Texto();
}
