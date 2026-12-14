using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.DTOs.Factura
{
    public class CrearFacturaDto
    {
        // Identifica el formulario: una venta de productos enviada dos veces no se repite.
        public Guid Operacion { get; set; } = Guid.NewGuid();
        public int IdCliente { get; set; }
        public int? IdOrdenServicio { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public int GarantiaDias { get; set; } = 0;
        public DateTime FechaFactura { get; set; } = DateTime.Today;
        // Lo recibido al facturar. Queda como pago, con el medio local de la factura.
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
        public List<CrearFacturaDetalleDto> Detalles { get; set; } = new();
    }
}
