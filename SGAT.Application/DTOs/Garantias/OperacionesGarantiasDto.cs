using System.ComponentModel.DataAnnotations;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

public abstract record CambioVersionadoGarantiaDto
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[]? Version { get; init; }
}

public sealed record RegistrarReclamoProveedorDto
{
    public Guid Operacion { get; init; }
    [Range(1, int.MaxValue)] public int IdLoteProducto { get; init; }
    [Required, EnumDataType(typeof(OrigenGarantiaProveedorEnum))]
    public OrigenGarantiaProveedorEnum? Origen { get; init; }
    [Range(1, int.MaxValue)] public int? IdGarantiaCliente { get; init; }
    [Range(1, int.MaxValue)] public int? IdSolicitudGarantia { get; init; }
    [Required] public DateTime? FechaDeteccion { get; init; }
    [Required, StringLength(255)] public string MotivoReclamo { get; init; } = string.Empty;
    [StringLength(255)] public string? JustificacionDeteccionRetrospectiva { get; init; }
    [StringLength(255)] public string? Observacion { get; init; }
}

public sealed record ReclamoParaEnvioDto : CambioVersionadoGarantiaDto
{
    [Range(1, int.MaxValue)] public int IdGarantiaProveedor { get; init; }
}

public sealed record AgruparEnvioProveedorDto
{
    public Guid Operacion { get; init; }
    [Required, MinLength(1)] public ReclamoParaEnvioDto[] Reclamos { get; init; } = [];
    [Required] public DateTime? FechaEnvio { get; init; }
}

public sealed record AnularReclamoProveedorDto : CambioVersionadoGarantiaDto
{
    [Required, StringLength(255)] public string Motivo { get; init; } = string.Empty;
}

public sealed record RegistrarProcesoProveedorDto : CambioVersionadoGarantiaDto
{
    [StringLength(255)] public string? Observacion { get; init; }
}

public sealed record AsignacionTransporteDto : CambioVersionadoGarantiaDto
{
    [Range(1, int.MaxValue)] public int IdReclamo { get; init; }
    public decimal? Envio { get; init; }
    public decimal? Retorno { get; init; }
}

public sealed record RegistrarTransporteAgrupadoDto
{
    public Guid ReferenciaEnvio { get; init; }
    [Required, StringLength(100)] public string Documento { get; init; } = string.Empty;
    public decimal? TotalEnvioDocumentado { get; init; }
    public decimal? TotalRetornoDocumentado { get; init; }
    [Required, MinLength(2), MaxLength(100)] public AsignacionTransporteDto[] Asignaciones { get; init; } = [];
}

public sealed record RegistrarRespuestaProveedorDto : CambioVersionadoGarantiaDto
{
    [Required, EnumDataType(typeof(TipoResolucionGarantiaProveedorEnum))]
    public TipoResolucionGarantiaProveedorEnum? TipoResolucion { get; init; }
    [Required] public DateTime? FechaRespuesta { get; init; }
    // Carta, correo o acta con la que respondió el proveedor.
    [Required(ErrorMessage = "Indica el soporte de la respuesta del proveedor."), StringLength(100)]
    public string Soporte { get; init; } = string.Empty;
    // Solo si la unidad nueva ya llegó. Si no, se registra después como recuperación.
    [Range(1, int.MaxValue)] public int? IdLoteProductoReemplazo { get; init; }
    [StringLength(255)] public string? Observacion { get; init; }
    public decimal? CostoEnvioAsignado { get; init; }
    public decimal? CostoRetornoAsignado { get; init; }
}

// Lo que el proveedor ya entregó a cambio: la unidad nueva o el dinero. Una promesa no es una recuperación.
public sealed record RegistrarRecuperacionProveedorDto : CambioVersionadoGarantiaDto
{
    public Guid Operacion { get; init; }
    [Required(ErrorMessage = "Indica la fecha en que se recibió.")] public DateTime? FechaRecuperacion { get; init; }
    [Required(ErrorMessage = "Indica el documento que lo soporta."), StringLength(100)] public string Documento { get; init; } = string.Empty;
    public decimal? Valor { get; init; }
    [Range(1, int.MaxValue)] public int? IdLoteProductoReemplazo { get; init; }
}

public sealed record RegistrarRecepcionProveedorDto : CambioVersionadoGarantiaDto
{
    public Guid Operacion { get; init; }
    [Required] public DateTime? FechaRecepcion { get; init; }
}

public sealed record RegistrarDestinoProveedorDto : CambioVersionadoGarantiaDto
{
    public Guid Operacion { get; init; }
    [Required, EnumDataType(typeof(DestinoFisicoGarantiaProveedorEnum))]
    public DestinoFisicoGarantiaProveedorEnum? DestinoFisico { get; init; }
    [Required] public DateTime? FechaDestinoEfectivo { get; init; }
    // Obligatorio cuando el destino es una baja.
    [StringLength(180)] public string? Motivo { get; init; }
}

public sealed record DecidirCoberturaGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required] public bool? Aprobar { get; init; }
    [Required, StringLength(255)] public string Motivo { get; init; } = string.Empty;
}

public sealed record RegistrarSuspensionGarantiaDto : CambioVersionadoGarantiaDto
{
    public DateTime? FechaInicio { get; init; }
    public DateTime? FechaFin { get; init; }
}

public sealed record RegistrarEntregaGarantiaDto : CambioVersionadoGarantiaDto
{
    [Required] public DateTime? FechaEntrega { get; init; }
    [Required, StringLength(255)] public string Constancia { get; init; } = string.Empty;
}

public sealed record RegistrarReemplazoGarantiaDto : CambioVersionadoGarantiaDto
{
    public Guid Operacion { get; init; }
    [Range(1, int.MaxValue)] public int IdLoteProductoReemplazo { get; init; }
    [Required] public DateTime? FechaEntrega { get; init; }
    [Required, StringLength(255)] public string Constancia { get; init; } = string.Empty;
    // Si el cliente entrega la defectuosa y pasa a ser del negocio. Se puede registrar después.
    [Required(ErrorMessage = "Indica si el cliente entrega la unidad defectuosa al negocio.")] public bool? RecibeOriginal { get; init; }
}

public sealed record RecibirUnidadReemplazadaDto : CambioVersionadoGarantiaDto
{
    public Guid Operacion { get; init; }
    [Required, StringLength(255)] public string Constancia { get; init; } = string.Empty;
}

public sealed record RegistrarCostosAtencionDto : CambioVersionadoGarantiaDto
{
    public decimal? CostoManoObraInterna { get; init; }
    public decimal? CostoServicioExterno { get; init; }
    public decimal? OtrosCostosGarantia { get; init; }
}
