using System.ComponentModel.DataAnnotations;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Producto
{
    public class CrearProductoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría válida.")]
        public int IdCategoriaProducto { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una marca válida.")]
        public int IdMarca { get; set; }

        [StringLength(100, ErrorMessage = "El código no puede superar los 100 caracteres.")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "La condición es obligatoria.")]
        [EnumDataType(typeof(CondicionProductoEnum), ErrorMessage = "La condición seleccionada no es válida.")]
        public string Condicion { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio de venta debe estar entre 0.01 y 99999999.99.")]
        public decimal PrecioVenta { get; set; }

        [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio con descuento debe estar entre 0 y 99999999.99.")]
        public decimal? PrecioDescuento { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock mínimo no puede ser negativo.")]
        public int StockMinimo { get; set; } = 0;
        public int? GarantiaDias { get; set; }
        public bool Activo { get; set; } = true;
    }
}
