using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Web.ViewModels.Account
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "El usuario es obligatorio.")]
        [StringLength(
            LimitesValidacion.EmailMaximo,
            ErrorMessage = "El usuario no puede superar los {1} caracteres.")]
        [Display(Name = "Usuario o correo")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(
            LimitesValidacion.PasswordMaximo,
            ErrorMessage = "La contraseña no puede superar los {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Recordarme en este equipo")]
        public bool RememberMe { get; set; }
    }
}