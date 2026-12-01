using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SGAT.Web.ViewModels.Proveedor
{
    public class ProveedorEditViewModel: ProveedorBaseViewModel
    {
        [BindNever]
        public int IdProveedor { get; set; }


        [BindNever]
        [Display(Name = "NIT / Identificación")]
        public string Nit { get; set; } = string.Empty;
    }
}