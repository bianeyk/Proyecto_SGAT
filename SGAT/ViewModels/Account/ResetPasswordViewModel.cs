using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;
using SGAT.Web.ModelBinding;

namespace SGAT.Web.ViewModels.Account
{
    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
        [StringLength(LimitesValidacion.EmailMaximo,ErrorMessage = "El correo no puede superar los {1} caracteres.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El token es obligatorio.")]
        [PreserveString]
        [StringLength(LimitesValidacion.TokenRecuperacionMaximo,ErrorMessage = "El token no puede superar los {1} caracteres.")]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
        [StringLength(LimitesValidacion.PasswordMaximo,MinimumLength = LimitesValidacion.PasswordMinimo,ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debes confirmar la contraseña.")]
        [StringLength(LimitesValidacion.PasswordMaximo,ErrorMessage = "La contraseña no puede superar los {1} caracteres.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword),ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}