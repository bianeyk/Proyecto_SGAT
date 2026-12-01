using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Proveedor;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface IProveedorRepository
        : IGenericRepository<Proveedor>
    {
        Task<Proveedor?> GetByNitAsync(string nit);

        Task<bool> NitExisteAsync(string nit);

        Task<PagedResult<Proveedor>> GetPageAsync(
            ProveedorFiltroDto filtro);
    }
}