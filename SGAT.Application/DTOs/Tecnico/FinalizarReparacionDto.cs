using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Tecnico
{
    public class FinalizarReparacionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [AllowedValues(EstadoOrden.Finalizado, EstadoOrden.NoReparable,
            ErrorMessage = "Selecciona el resultado técnico.")]
        public EstadoOrden Resultado { get; set; }

        [Required(ErrorMessage = "La solución aplicada o el motivo es obligatorio.")]
        [StringLength(2000, MinimumLength = 3, ErrorMessage = "La solución aplicada o el motivo debe tener entre 3 y 2000 caracteres.")]
        public string SolucionAplicada { get; set; } = string.Empty;

        [Importe]
        [Range(0, 99999999.99, ErrorMessage = "El costo final debe ser mayor o igual a 0.")]
        public decimal CostoFinal { get; set; }

        // Solo tras una reevaluación: el costo que se le mostró al técnico y su confirmación si no lo cambia.
        [Importe]
        public decimal? CostoAnterior { get; set; }
        public bool CostoConfirmado { get; set; }

        // Versión de la orden que el técnico tenía a la vista. Obligatoria tras una reevaluación.
        [StringLength(24)]
        public string? Version { get; set; }
    }
}
