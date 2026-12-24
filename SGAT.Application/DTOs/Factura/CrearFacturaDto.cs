using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Factura
{
    public class CrearFacturaDto
    {
        // Identifica el formulario: una venta de productos enviada dos veces no se repite.
        public Guid Operacion { get; set; } = Guid.NewGuid();
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un cliente válido.")]
        public int IdCliente { get; set; }
        public int? IdOrdenServicio { get; set; }

        [Required(ErrorMessage = "El método de pago es obligatorio.")]
        [StringLength(20, ErrorMessage = "El método de pago no puede superar los 20 caracteres.")]
        public string MetodoPago { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Las observaciones no pueden superar los 2000 caracteres.")]
        public string? Observaciones { get; set; }

        [Range(0, 3650, ErrorMessage = "La garantía debe estar entre 0 y 3650 días.")]
        public int GarantiaDias { get; set; } = 0;

        public DateTime FechaFactura { get; set; } = DateTime.Today;
        // Lo recibido al facturar. Queda como pago, con el medio local de la factura.
        [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "El abono inicial debe estar entre 0 y 99999999.99.")]
        public decimal AbonoInicial { get; set; }
        public string? ReferenciaPago { get; set; }
        public string? ObservacionPago { get; set; }
        public bool FacturaElectronica { get; set; }
        public string CodigoDocumentoCliente { get; set; } = "13";
        public string CodigoOrganizacionLegal { get; set; } = "2";
        public string CodigoTributoCliente { get; set; } = "ZZ";
        public string CodigoMunicipioCliente { get; set; } = string.Empty;
        public string ResponsabilidadesCliente { get; set; } = "R-99-PN";
        public string? RazonSocialCliente { get; set; }
        public string? NombresCliente { get; set; }
        public string? ApellidosCliente { get; set; }
        public string? FechaVencimiento { get; set; }
        public string FormaPagoFactus { get; set; } = "1";
        public string MetodoPagoFactus { get; set; } = "10";

        [MinLength(1, ErrorMessage = "La factura debe tener al menos un detalle.")]
        public List<CrearFacturaDetalleDto> Detalles { get; set; } = new();
    }
}
