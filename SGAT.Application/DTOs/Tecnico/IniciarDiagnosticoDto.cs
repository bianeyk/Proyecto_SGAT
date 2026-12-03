using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Tecnico
{
    public class IniciarDiagnosticoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [StringLength(450, ErrorMessage = "El ID del técnico no puede superar los 450 caracteres.")]
        public string TecnicoId { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La falla reportada no puede superar los 500 caracteres.")]
        public string? FallaReportada { get; set; }
    }
}
