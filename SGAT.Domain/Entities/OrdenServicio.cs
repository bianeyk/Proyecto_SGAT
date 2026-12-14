using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Domain.Entities
{
    public class OrdenServicio
    {
        public int IdOrdenServicio { get; set; }

        public int? IdEquipo { get; set; }
        public int? IdGarantiaCliente { get; set; }
        public int IdEstadoServicio { get; set; }

        public string IdUsuarioCrea { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;

        public byte[] Version { get; set; } = [];

        public string? Diagnostico { get; set; }

        public decimal CostoTotal { get; set; } = 0;
        public decimal Abono { get; set; } = 0;

        // Garantía general del servicio. Los repuestos tienen cada uno la suya.
        public int? GarantiaDias { get; set; }

        public decimal? CostoManoObraInterna { get; set; }
        public decimal? CostoServicioExterno { get; set; }
        public decimal? OtrosCostosGarantia { get; set; }

        public PrioridadEnum Prioridad { get; set; } =
            PrioridadEnum.MEDIA;

        public EstadoOrden EstadoOrden { get; set; } =
            EstadoOrden.PendienteRevision;

        public TipoAtencionOrdenServicioEnum? TipoAtencion { get; set; }
        public CoberturaGarantiaEnum? CoberturaGarantia { get; set; }

        public string? MotivoDecisionCobertura { get; set; }
        public string? IdUsuarioDecisionCobertura { get; set; }
        public DateTime? FechaDecisionCobertura { get; set; }

        public DateTime FechaIngreso { get; set; } = DateTime.Now;
        public DateTime? FechaPrometida { get; set; }
        public DateTime? FechaCierre { get; set; }

        public DateTime? FechaInicioSuspension { get; set; }
        public DateTime? FechaFinSuspension { get; set; }
        public DateTime? FechaEntrega { get; set; }
        // Todo resuelto: libera el equipo para otra orden. FechaCierre es el cierre técnico.
        public DateTime? FechaCierreAdministrativo { get; set; }

        public string? Observaciones { get; set; }

        // Navegaciones
        public Equipo? Equipo { get; set; }

        public EstadoServicio EstadoServicio { get; set; } = null!;

        public GarantiaCliente? GarantiaCliente { get; set; }

        public ApplicationUser? UsuarioDecisionCobertura { get; set; }

        public ApplicationUser UsuarioCrea { get; set; } = null!;

        public DiagnosticoTecnico? DiagnosticoTecnico { get; set; }

        public ICollection<BitacoraTecnica> Bitacoras { get; set; } =
            new List<BitacoraTecnica>();

        public ICollection<OrdenServicioDetalle> Detalles { get; set; } =
            new List<OrdenServicioDetalle>();

        public ICollection<OrdenServicioDetalleProducto> DetallesProducto { get; set; } =
            new List<OrdenServicioDetalleProducto>();

        public ICollection<Factura> Facturas { get; set; } =
            new List<Factura>();

        public ICollection<HistorialServicio> HistorialesServicio { get; set; } =
            new List<HistorialServicio>();

        public ICollection<PagoCartera> PagosCartera { get; set; } =
            new List<PagoCartera>();
    }
}