using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Domain.Entities
{
    public class OrdenServicio
    {
        public int IdOrdenServicio { get; set; }

        public int? IdEquipo { get; set; }
        public int? IdGarantiaCliente { get; set; }
        public string IdUsuarioCrea { get; set; } = string.Empty;
        public int IdEstadoServicio { get; set; }

        public string Codigo { get; set; } = string.Empty;
        public string? Diagnostico { get; set; }
        public decimal CostoTotal { get; set; } = 0;
        public decimal Abono { get; set; } = 0;
        public decimal? CostoManoObraInterna { get; set; }
        public decimal? CostoServicioExterno { get; set; }
        public decimal? OtrosCostosGarantia { get; set; }
        public PrioridadEnum Prioridad { get; set; } = PrioridadEnum.MEDIA;
        public EstadoOrden EstadoOrden { get; set; } = EstadoOrden.PendienteRevision;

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
        public DateTime? FechaEntrega { get; set; } // Entrega efectiva.

        public string? Observaciones { get; set; }
        public byte[] Version { get; set; } = Array.Empty<byte>();

        // Navegacion
        public Equipo? Equipo { get; set; }
        public GarantiaCliente? GarantiaCliente { get; set; }
        public ApplicationUser? UsuarioDecisionCobertura { get; set; }
        public ApplicationUser UsuarioCrea { get; set; } = null!;
        //revisar
        public EstadoServicio EstadoServicio { get; set; } = null!;
        public DiagnosticoTecnico? DiagnosticoTecnico { get; set; }
        public ICollection<BitacoraTecnica> Bitacoras { get; set; } = new List<BitacoraTecnica>();
        public ICollection<OrdenServicioDetalle> Detalles { get; set; } = new List<OrdenServicioDetalle>();
        public ICollection<OrdenServicioDetalleProducto> DetallesProducto { get; set; } = new List<OrdenServicioDetalleProducto>();
        public ICollection<Factura> Facturas { get; set; } = new List<Factura>();
        public ICollection<HistorialServicio> HistorialesServicio { get; set; } = new List<HistorialServicio>();
        public ICollection<PagoCartera> PagosCartera { get; set; } = new List<PagoCartera>();
    }
}
