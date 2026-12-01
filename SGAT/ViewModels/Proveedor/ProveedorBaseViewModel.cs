using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Web.ViewModels.Proveedor
{
    public abstract class ProveedorBaseViewModel
        : IValidatableObject
    {
        [Required(ErrorMessage ="El nombre del proveedor es obligatorio.")]
        [StringLength(LimitesValidacion.NombreProveedorMaximo,ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        [Display(Name = "Nombre o razón social")]
        public string Nombre { get; set; } = string.Empty;


        [StringLength(LimitesValidacion.ContactoProveedorMaximo,ErrorMessage = "El contacto no puede superar los {1} caracteres.")]
        [Display(Name = "Persona de contacto")]
        public string? Contacto { get; set; }


        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(LimitesValidacion.TelefonoProveedorMaximo,ErrorMessage = "El teléfono no puede superar los {1} caracteres.")]
        [RegularExpression(PatronesValidacionProveedor.Telefono,ErrorMessage = "El teléfono debe contener entre 7 y 15 dígitos y un formato válido.")]
        [DataType(DataType.PhoneNumber)]
        [Display(Name = "Teléfono")]

        public string Telefono { get; set; } = string.Empty;

        [StringLength(LimitesValidacion.EmailProveedorMaximo,ErrorMessage = "El correo no puede superar los {1} caracteres.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
        [Display(Name = "Correo electrónico")]
        public string? Email { get; set; }


        [StringLength(LimitesValidacion.DireccionProveedorMaximo,ErrorMessage = "La dirección no puede superar los {1} caracteres.")]
        [Display(Name = "Dirección")]
        public string? Direccion { get; set; }


        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (!string.IsNullOrWhiteSpace(Telefono))
            {
                var cantidadDigitos = Telefono.Count(c => c >= '0' && c <= '9');

                if (cantidadDigitos < 7 || cantidadDigitos > 15)
                {
                    yield return new ValidationResult(
                        "El teléfono debe contener entre 7 y 15 dígitos.",
                        new[] { nameof(Telefono) });
                }
            }
        }
    }
}