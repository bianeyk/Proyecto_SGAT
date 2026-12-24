using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Application.DTOs.Usuario
{
    public class UsuarioEditDto
    {
        [Required(ErrorMessage = "El identificador del usuario es obligatorio.")]
        [StringLength(LimitesValidacion.IdentityIdMaximo,
            ErrorMessage = "El identificador no puede superar los {1} caracteres.")]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [StringLength(LimitesValidacion.NombreUsuarioMaximo,
            ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string NombreCompleto { get; set; } = string.Empty;

        public bool Activo { get; set; }

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [StringLength(LimitesValidacion.NombreRolMaximo,
            ErrorMessage = "El rol no puede superar los {1} caracteres.")]
        public string Rol { get; set; } = string.Empty;
    }
}
