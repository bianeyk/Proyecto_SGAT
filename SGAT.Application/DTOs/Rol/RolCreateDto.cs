using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Application.DTOs.Rol
{
    public class RolCreateDto
    {
        [Required(ErrorMessage = "El nombre del rol es obligatorio.")]
        [StringLength(LimitesValidacion.NombreRolMaximo,
            ErrorMessage = "El nombre del rol no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;
    }
}
