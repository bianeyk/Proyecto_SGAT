using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Tecnico
{
    public class RegistrarDiagnosticoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "El diagnóstico detallado es obligatorio.")]
        [StringLength(2000, MinimumLength = 3, ErrorMessage = "El diagnóstico detallado debe tener entre 3 y 2000 caracteres.")]
        public string DiagnosticoDetallado { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "La causa no puede superar los 1000 caracteres.")]
        public string? Causa { get; set; }

        [StringLength(1000, ErrorMessage = "La recomendación no puede superar los 1000 caracteres.")]
        public string? Recomendacion { get; set; }

        public bool RequiereRepuestos { get; set; }

        [StringLength(1000, ErrorMessage = "Los repuestos sugeridos no pueden superar los 1000 caracteres.")]
        public string? RepuestosSugeridos { get; set; }

        [Importe]
        [Range(0, 99999999.99, ErrorMessage = "El costo de mano de obra debe ser un valor válido mayor o igual a 0.")]
        public decimal CostoManoDeObra { get; set; }

        [AllowedValues(EstadoOrden.EnDiagnostico, EstadoOrden.EsperandoRepuestos, EstadoOrden.EnReparacion,
            ErrorMessage = "Selecciona un avance válido para el diagnóstico técnico.")]
        public EstadoOrden Progreso { get; set; }
    }
}
