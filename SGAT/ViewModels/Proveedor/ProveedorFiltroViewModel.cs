using System.ComponentModel.DataAnnotations;
using SGAT.Application.Constants;

namespace SGAT.Web.ViewModels.Proveedor
{
    public class ProveedorFiltroViewModel : IValidatableObject
    {
        [Display(Name = "Buscar proveedor")]
        public string? Termino { get; set; }

        [Display(Name = "Estado")]
        public bool? Activo { get; set; }

        [Range(PaginacionProveedor.PaginaMinima,PaginacionProveedor.PaginaMaxima,ErrorMessage = "La página debe estar entre {1} y {2}.")]
        public int Pagina { get; set; } = PaginacionProveedor.PaginaMinima;

        [Display(Name = "Registros por página")]
        public int TamanoPagina { get; set; } = PaginacionProveedor.TamanoPredeterminado;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Termino is not null)
            {
                if (Termino.Length >
                    PaginacionProveedor.MaxLongitudBusqueda)
                {
                    yield return new ValidationResult(
                        $"La búsqueda no puede superar los " +
                        $"{PaginacionProveedor.MaxLongitudBusqueda} caracteres.",
                        new[] { nameof(Termino) });
                }

                if (Termino.Any(char.IsControl))
                {
                    yield return new ValidationResult(
                        "La búsqueda contiene caracteres no permitidos.",
                        new[] { nameof(Termino) });
                }

                var termino = Termino.Trim();

                if (termino.Length > 0 &&
                    termino.Length <
                    PaginacionProveedor.MinLongitudBusqueda)
                {
                    yield return new ValidationResult(
                        $"La búsqueda debe contener al menos " +
                        $"{PaginacionProveedor.MinLongitudBusqueda} caracteres.",
                        new[] { nameof(Termino) });
                }
            }

            if (!PaginacionProveedor.TamanosPermitidos
                .Contains(TamanoPagina))
            {
                yield return new ValidationResult(
                    "El tamaño de página seleccionado no es válido.",
                    new[] { nameof(TamanoPagina) });
            }
        }
    }
}