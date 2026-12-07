using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.DTOs.Factura
{
    public class CrearFacturaDetalleDto
    {
        public string Tipo { get; set; } = string.Empty; //"PRODUCTO" o "SERVICIO"
        public int? IdProducto { get; set; }
        public int? IdServicio { get; set; }
        public int? IdLoteProducto { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal ValorImpuesto { get; set; }
        public string CodigoUnidadMedida { get; set; } = "94";
        public string CodigoEstandar { get; set; } = "999";
        public string CodigoImpuesto { get; set; } = "01";
        public decimal TarifaImpuesto { get; set; } = 19m;
    }
}
