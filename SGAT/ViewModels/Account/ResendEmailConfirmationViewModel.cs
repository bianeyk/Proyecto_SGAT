using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Web.ViewModels.Account
{
    public class ResendEmailConfirmationViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(
            LimitesValidacion.EmailMaximo,
            ErrorMessage = "El correo no puede superar los {1} caracteres.")]
        [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;
    }
}
