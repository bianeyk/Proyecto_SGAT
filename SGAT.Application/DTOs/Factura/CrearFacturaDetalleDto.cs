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
        // Se elige en cada línea de una factura electrónica. SGAT no supone ninguna.
        public decimal? TarifaImpuesto { get; set; }
        // Solo en productos. Sin valor se usa el del catálogo o el sugerido para su condición.
        public int? GarantiaDias { get; set; }
        // Unidades elegidas al vender. Las que falten las toma SGAT, de la más antigua a la más nueva.
        public List<int> Unidades { get; set; } = [];
        // Solo para mostrar: los seriales de las unidades de la línea.
        public List<string> Seriales { get; set; } = [];
    }
}
