using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.DTOs.Usuario
{
    public sealed class UsuarioFiltroDto
    {
        [StringLength(100, MinimumLength = 2,
            ErrorMessage = "El término de búsqueda debe tener entre {2} y {1} caracteres.")]
        public string? Termino { get; set; }

        public bool? Activo { get; set; }

        public string? Rol { get; set; }

        [Range(PaginacionHelper.PaginaMinima, PaginacionHelper.PaginaMaxima,
            ErrorMessage = "La página debe estar entre {1} y {2}.")]
        public int Pagina { get; set; } = PaginacionHelper.PaginaMinima;

        [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre {1} y {2}.")]
        public int TamanoPagina { get; set; } = PaginacionHelper.TamanoPredeterminado;
    }
}
