using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Tecnico
{
    public class IniciarDiagnosticoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID de la orden debe ser un número entero positivo.")]
        public int OrdenId { get; set; }

        [StringLength(500, ErrorMessage = "La falla reportada no puede superar los 500 caracteres.")]
        public string? FallaReportada { get; set; }
    }
}
