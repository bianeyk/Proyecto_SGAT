using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.Constants;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Proveedor;

namespace SGAT.Web.ViewModels.Proveedor
{
    public class ProveedorIndexViewModel
    {
        public ProveedorFiltroViewModel Filtro { get; set; } = new();

        [BindNever]
        public PagedResult<ProveedorDto> Resultado { get; set; } = new();


        public int TotalPaginas
        {
            get
            {
                var tamanoPagina = PaginacionProveedor.NormalizarTamano(Filtro.TamanoPagina);

                var totalPaginas = (int)Math.Ceiling((double)Resultado.TotalCount / tamanoPagina);

                return Math.Clamp(
                    totalPaginas,
                    PaginacionProveedor.PaginaMinima,
                    PaginacionProveedor.PaginaMaxima);
            }
        }


        public bool TienePaginaAnterior => Filtro.Pagina > PaginacionProveedor.PaginaMinima;
        public bool TienePaginaSiguiente => Filtro.Pagina < TotalPaginas;
        public int TotalProveedores => Resultado.ActiveCount + Resultado.InactiveCount;
    }
}