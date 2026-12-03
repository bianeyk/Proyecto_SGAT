using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Tecnico
{
    public class AgregarNotaBitacoraDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [Required(ErrorMessage = "La nota es obligatoria.")]
        [StringLength(1000, MinimumLength = 2, ErrorMessage = "La nota debe tener entre 2 y 1000 caracteres.")]
        public string Nota { get; set; } = string.Empty;
    }
}
