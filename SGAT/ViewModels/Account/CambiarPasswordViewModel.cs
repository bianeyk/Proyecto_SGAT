using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Web.ViewModels.Account
{
    public class CambiarPasswordViewModel
    {
        [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
        [StringLength(
            LimitesValidacion.PasswordMaximo,
            ErrorMessage = "La contraseña no puede superar los {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña actual")]
        public string PasswordActual { get; set; } = string.Empty;

        [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
        [StringLength(LimitesValidacion.PasswordMaximo,MinimumLength = LimitesValidacion.PasswordMinimo,ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string NuevaPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debes confirmar la nueva contraseña.")]
        [StringLength(LimitesValidacion.PasswordMaximo,ErrorMessage = "La contraseña no puede superar los {1} caracteres.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NuevaPassword),ErrorMessage = "Las contraseñas no coinciden.")]
        [Display(Name = "Confirmar nueva contraseña")]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}