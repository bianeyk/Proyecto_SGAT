using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Tecnico
{
    public class FinalizarReparacionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "La solución aplicada es obligatoria.")]
        [StringLength(2000, MinimumLength = 3, ErrorMessage = "La solución aplicada debe tener entre 3 y 2000 caracteres.")]
        public string SolucionAplicada { get; set; } = string.Empty;

        [Range(0, 99999999.99, ErrorMessage = "El costo final debe ser mayor o igual a 0.")]
        public decimal CostoFinal { get; set; }
    }
}
