using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

public abstract record RecepcionGarantiaDto
{
    public Guid Operacion { get; init; }
    [Range(1, int.MaxValue)] public int? IdEquipo { get; init; }
    [Required, StringLength(1000)] public string FallaReportada { get; init; } = string.Empty;
    [Required, StringLength(500)] public string EstadoFisico { get; init; } = string.Empty;
    [StringLength(500)] public string? Accesorios { get; init; }
}

public sealed record RegistrarSolicitudGarantiaDto : RecepcionGarantiaDto
{
    [Range(1, int.MaxValue)] public int IdGarantiaCliente { get; init; }
}

// Lo facturado no tiene una garantía registrada: se recibe para evaluarlo.
public sealed record RegistrarSolicitudSinGarantiaDto : RecepcionGarantiaDto
{
    [Range(1, int.MaxValue)] public int IdFactura { get; init; }
    [Range(1, int.MaxValue)] public int IdFacturaDetalle { get; init; }
}

// La entrega y los días solo se piden si SGAT no los tiene.
public sealed record ReconocerGarantiaDto : CambioVersionadoGarantiaDto
{
    public DateTime? FechaEntrega { get; init; }
    [Range(1, 3650)] public int? GarantiaDias { get; init; }
    [Required, StringLength(255)] public string Sustento { get; init; } = string.Empty;
}

public sealed record AsignarTecnicoGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required, StringLength(450)] public string IdTecnico { get; init; } = string.Empty;
    [StringLength(255)] public string? Motivo { get; init; } // obligatorio al reasignar
}

public sealed record RegistrarDiagnosticoGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required, StringLength(1000)] public string Causa { get; init; } = string.Empty;
    [Required, StringLength(2000)] public string Hallazgos { get; init; } = string.Empty;
    [Required, StringLength(1000)] public string Recomendacion { get; init; } = string.Empty;
}

public sealed record RegistrarResultadoGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required] public bool? Reparado { get; init; }
    [Required, StringLength(1000)] public string Detalle { get; init; } = string.Empty;
}

public sealed record VincularOrdenGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required, StringLength(50)] public string CodigoOrden { get; init; } = string.Empty;
}

public sealed record CerrarSolicitudGarantiaDto : CambioVersionadoGarantiaDto;

public sealed record FiltroSolicitudesGarantiaDto(
    int? IdGarantiaCliente = null, string? Codigo = null, string? Cliente = null, int? IdFactura = null,
    string? Serial = null, EstadoSolicitudGarantiaEnum? Estado = null, string? IdTecnico = null,
    DateTime? Desde = null, DateTime? HastaExclusiva = null, PaginaGarantiasDto? Pagina = null);

public sealed record TecnicoGarantiaDto(string Id, string Nombre);

public sealed record SolicitudGarantiaResumenDto
{
    public int IdSolicitudGarantia { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public int? IdGarantiaCliente { get; init; }
    public string Cliente { get; init; } = string.Empty;
    public string Concepto { get; init; } = string.Empty;
    public string? Equipo { get; init; }
    public string? Tecnico { get; init; }
    public EstadoSolicitudGarantiaEnum Estado { get; init; }
    public CoberturaGarantiaEnum Decision { get; init; }
    public DateTime FechaRecepcion { get; init; }
    public DateTime? FechaEntrega { get; init; }
    public DateTime? FechaCierre { get; init; }
}

public sealed record SolicitudGarantiaDetalleDto
{
    public required SolicitudGarantiaResumenDto Resumen { get; init; }
    public int? IdEquipo { get; init; }
    public int? IdOrdenServicio { get; init; }
    public string? CodigoOrden { get; init; }
    public int IdFactura { get; init; }
    public int IdFacturaDetalle { get; init; }
    public string NumeroFactura { get; init; } = string.Empty;
    public string TipoFacturado { get; init; } = string.Empty;
    public int? IdLoteProducto { get; init; }
    public string? Serial { get; init; }
    public string FallaReportada { get; init; } = string.Empty;
    public string? EstadoFisico { get; init; }
    public string? Accesorios { get; init; }
    public string RecibidaPor { get; init; } = string.Empty;
    public string? IdTecnico { get; init; }
    public DateTime? FechaAsignacion { get; init; }
    public string? Causa { get; init; }
    public string? Hallazgos { get; init; }
    public string? Recomendacion { get; init; }
    public string? DiagnosticadaPor { get; init; }
    public DateTime? FechaDiagnostico { get; init; }
    public string? MotivoDecision { get; init; }
    public string? DecididaPor { get; init; }
    public DateTime? FechaDecision { get; init; }
    public DateTime? FechaInicioSuspension { get; init; }
    public DateTime? FechaFinSuspension { get; init; }
    public CostosAtencionGarantiaDto Costos { get; init; } = new(null, null, null);
    public byte[] Version { get; init; } = [];
}

public sealed record EventoGarantiaDto(DateTime Fecha, string Evento, string Usuario, string? Detalle);

// Obligaciones que siguen abiertas en lo que está vinculado a la solicitud.
public sealed record VinculosSolicitudDto(
    bool OrdenConResultado, bool OrdenEntregada, bool OrdenCerrada, bool ReclamoProveedorAbierto,
    DestinoFisicoGarantiaProveedorEnum? UltimoDestino)
{
    public bool SinPendientesDeOrden => OrdenConResultado && OrdenEntregada && OrdenCerrada;
}

// Lo que el técnico de la garantía puede ver de la orden vinculada: sin costos ni comentarios, que pueden traerlos.
public sealed record AvanceOrdenGarantiaDto(
    string Estado, EstadoOrden Avance, string? Responsable, bool RequiereRepuestos, string? Diagnostico, string? Solucion,
    DateTime FechaIngreso, DateTime? FechaCierreTecnico, DateTime? FechaEntrega, IReadOnlyList<PasoOrdenGarantiaDto> Pasos);

public sealed record PasoOrdenGarantiaDto(DateTime Fecha, EstadoOrden? Avance, string Estado, string Usuario);
