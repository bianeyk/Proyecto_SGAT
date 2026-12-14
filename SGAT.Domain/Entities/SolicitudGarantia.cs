using SGAT.SGAT.Domain.Enums;

namespace SGAT.Domain.Entities
{
    // Reclamación de algo facturado, con su diagnóstico incluido.
    public class SolicitudGarantia
    {
        public int IdSolicitudGarantia { get; set; }
        public string Codigo { get; set; } = string.Empty;

        public int IdFacturaDetalle { get; set; }
        public int? IdGarantiaCliente { get; set; } // null: se recibió sin garantía registrada
        public int? IdEquipo { get; set; } // null en venta directa
        public int? IdOrdenServicio { get; set; } // solo si la intervención necesita una orden real

        public EstadoSolicitudGarantiaEnum Estado { get; set; } = EstadoSolicitudGarantiaEnum.RECIBIDA;

        // Recepción
        public string FallaReportada { get; set; } = string.Empty;
        public string? EstadoFisico { get; set; }
        public string? Accesorios { get; set; }
        public string IdUsuarioRecibe { get; set; } = string.Empty;
        public DateTime FechaRecepcion { get; set; }

        // Asignación
        public string? IdTecnico { get; set; }
        public DateTime? FechaAsignacion { get; set; }

        // Diagnóstico
        public string? Causa { get; set; }
        public string? Hallazgos { get; set; }
        public string? Recomendacion { get; set; }
        public string? IdUsuarioDiagnostico { get; set; }
        public DateTime? FechaDiagnostico { get; set; }

        // Decisión de cobertura
        public CoberturaGarantiaEnum Decision { get; set; } = CoberturaGarantiaEnum.PENDIENTE;
        public string? MotivoDecision { get; set; }
        public string? IdUsuarioDecision { get; set; }
        public DateTime? FechaDecision { get; set; }

        public DateTime? FechaInicioSuspension { get; set; }
        public DateTime? FechaFinSuspension { get; set; }

        public decimal? CostoManoObraInterna { get; set; }
        public decimal? CostoServicioExterno { get; set; }
        public decimal? OtrosCostos { get; set; }

        public DateTime? FechaEntrega { get; set; }
        public DateTime? FechaCierre { get; set; }

        public byte[] Version { get; set; } = [];

        // Navegacion
        public FacturaDetalle FacturaDetalle { get; set; } = null!;
        public GarantiaCliente? GarantiaCliente { get; set; }
        public Equipo? Equipo { get; set; }
        public OrdenServicio? OrdenServicio { get; set; }
        public ApplicationUser UsuarioRecibe { get; set; } = null!;
        public ApplicationUser? Tecnico { get; set; }
        public ApplicationUser? UsuarioDiagnostico { get; set; }
        public ApplicationUser? UsuarioDecision { get; set; }
    }
}
