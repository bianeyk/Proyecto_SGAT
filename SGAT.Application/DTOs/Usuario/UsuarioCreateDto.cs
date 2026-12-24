using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Application.DTOs.Usuario
{
    public class UsuarioCreateDto
    {
        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [StringLength(LimitesValidacion.NombreUsuarioMaximo,
            ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [StringLength(LimitesValidacion.EmailMaximo,
            ErrorMessage = "El correo no puede superar los {1} caracteres.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(LimitesValidacion.PasswordMaximo,
            MinimumLength = LimitesValidacion.PasswordMinimo,
            ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debes confirmar la contraseña.")]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [StringLength(LimitesValidacion.NombreRolMaximo,
            ErrorMessage = "El rol no puede superar los {1} caracteres.")]
        public string Rol { get; set; } = string.Empty;
    }
}
