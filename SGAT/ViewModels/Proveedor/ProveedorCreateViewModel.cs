using System.ComponentModel.DataAnnotations;
using SGAT.Domain.Constants;

namespace SGAT.Web.ViewModels.Proveedor
{
    public class ProveedorCreateViewModel: ProveedorBaseViewModel
    {
        [Required(ErrorMessage = "La identificación del proveedor es obligatoria.")]
        [StringLength(LimitesValidacion.NitProveedorMaximo,ErrorMessage = "La identificación no puede superar los {1} caracteres.")]
        [RegularExpression(@"^[A-Za-z0-9]+(?:[./-][A-Za-z0-9]+)*$",ErrorMessage = "La identificación contiene caracteres o separadores no permitidos.")]
        [Display(Name = "NIT / Identificación")]
        public string Nit { get; set; } = string.Empty;
    }
}