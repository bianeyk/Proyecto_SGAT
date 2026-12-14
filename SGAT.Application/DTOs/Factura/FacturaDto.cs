using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.DTOs.Factura
{
    public class FacturaDto
    {
        public int IdFactura { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public string  Cliente{ get; set; } = string.Empty;
        public string? OrdenServicio { get; set; }
        public int? IdOrdenServicio { get; set; }
        public int GarantiaDias { get; set; }
        public int? GarantiaDiasOrden { get; set; } // la general del servicio: la define la orden
        public DateTime? FechaVencimiento { get; set; }
        public bool AdmiteEdicion { get; set; }
        public bool TienePagos { get; set; }
        // Facturas anteriores: lo que bajó el saldo sin quedar como pago.
        public decimal AbonoSinRegistro { get; set; }
        public bool TieneUnidades { get; set; }
        public bool TieneGarantias { get; set; }
        public bool FaltaGarantia { get; set; }
        public bool PorEntregar { get; set; }
        public bool EsperaValidacion { get; set; }
        public string? CodigoOrden { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Iva { get; set; }
        public decimal ValorIva { get; set; }
        public decimal Total { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaFactura { get; set; }
        public string? Observaciones { get; set; }
        public int IdCliente { get; set; }
        public string? FacturaElectronicaEstado { get; set; }
        public string? NumeroFacturaFactus { get; set; }
        public string? CufeFactus { get; set; }
        public string? RespuestaFactus { get; set; }
        public List<CrearFacturaDetalleDto> Detalles { get; set; } = new();
    }
}
