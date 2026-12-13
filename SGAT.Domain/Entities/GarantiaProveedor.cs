using SGAT.SGAT.Domain.Enums;

namespace SGAT.Domain.Entities
{
    public class GarantiaProveedor
    {
        public int IdGarantiaProveedor { get; set; }

        public int IdLoteProducto { get; set; }
        public int IdProveedor { get; set; }
        public int? IdGarantiaCliente { get; set; }
        public int? IdOrdenServicio { get; set; }
        public int? IdSolicitudGarantia { get; set; }
        public int? IdLoteProductoReemplazo { get; set; }

        public int? Cantidad { get; set; }
        public OrigenGarantiaProveedorEnum? Origen { get; set; }
        public EstadoGarantiaProveedorEnum? Estado { get; set; }
        public Guid? ReferenciaEnvio { get; set; }
        public TipoResolucionGarantiaProveedorEnum? TipoResolucion { get; set; }
        public DestinoFisicoGarantiaProveedorEnum? DestinoFisico { get; set; }
        public string? MotivoReclamo { get; set; }
        public string? Observacion { get; set; }
        public string? JustificacionDeteccionRetrospectiva { get; set; }

        // Fechas efectivas en hora colombiana. La detección de un día anterior al registro local exige justificación.
        // Comparar en una referencia temporal común y preservar las fechas históricas.
        public DateTime? FechaDeteccion { get; set; }
        public DateTime? FechaEnvio { get; set; }
        public DateTime? FechaRespuesta { get; set; } // Respuesta final del proveedor.
        public DateTime? FechaRecepcion { get; set; }
        public DateTime? FechaDestinoEfectivo { get; set; }

        // Instantes de auditoría y cierre interno en UTC para operaciones nuevas.
        public DateTime? FechaRegistro { get; set; }
        public DateTime? FechaCierre { get; set; }
        public DateTime? FechaUltimaModificacion { get; set; }

        public string? IdUsuarioRegistro { get; set; }
        public string? IdUsuarioEnvio { get; set; }
        public string? IdUsuarioCierre { get; set; }

        public decimal? CostoEnvio { get; set; }
        public decimal? CostoRetorno { get; set; }
        public decimal? ValorRecuperado { get; set; }
        public string? ReferenciaDocumentoCompensacion { get; set; }

        public byte[] Version { get; set; } = Array.Empty<byte>();

        public LoteProducto LoteProducto { get; set; } = null!;
        public Proveedor Proveedor { get; set; } = null!;
        public GarantiaCliente? GarantiaCliente { get; set; }
        public OrdenServicio? OrdenServicio { get; set; }
        public SolicitudGarantia? SolicitudGarantia { get; set; }
        public LoteProducto? LoteProductoReemplazo { get; set; }

        public ApplicationUser? UsuarioRegistro { get; set; }
        public ApplicationUser? UsuarioEnvio { get; set; }
        public ApplicationUser? UsuarioCierre { get; set; }
    }
}
