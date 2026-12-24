using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Factura
{
    public class CrearFacturaDetalleDto
    {
        [Required(ErrorMessage = "Selecciona el tipo de detalle.")]
        [RegularExpression("^(PRODUCTO|SERVICIO)$", ErrorMessage = "El tipo de detalle debe ser PRODUCTO o SERVICIO.")]
        public string Tipo { get; set; } = string.Empty; //"PRODUCTO" o "SERVICIO"
        public int? IdProducto { get; set; }
        public int? IdServicio { get; set; }
        public int? IdLoteProducto { get; set; }

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public int Cantidad { get; set; }

        [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio unitario debe estar entre 0 y 99999999.99.")]
        public decimal PrecioUnitario { get; set; }

        public decimal ValorImpuesto { get; set; }

        [StringLength(10, ErrorMessage = "El código de unidad de medida no puede superar los 10 caracteres.")]
        public string CodigoUnidadMedida { get; set; } = "94";

        [StringLength(10, ErrorMessage = "El código estándar no puede superar los 10 caracteres.")]
        public string CodigoEstandar { get; set; } = "999";

        [StringLength(10, ErrorMessage = "El código de impuesto no puede superar los 10 caracteres.")]
        public string CodigoImpuesto { get; set; } = "01";
        // Se elige en cada línea de una factura electrónica. SGAT no supone ninguna.
        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ErrorMessage = "La tarifa de impuesto debe estar entre 0 y 100.")]
        public decimal? TarifaImpuesto { get; set; }
        // Solo en productos. Sin valor se usa el del catálogo o el sugerido para su condición.
        public int? GarantiaDias { get; set; }
        // Unidades elegidas al vender. Las que falten las toma SGAT, de la más antigua a la más nueva.
        public List<int> Unidades { get; set; } = [];
        // Solo para mostrar: los seriales de las unidades de la línea.
        public List<string> Seriales { get; set; } = [];
    }
}
