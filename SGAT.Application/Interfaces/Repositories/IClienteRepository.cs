using SGAT.Domain.Entities;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface IClienteRepository:IGenericRepository<Cliente>
    {
        Task<Cliente?> GetByNumDocAsync(string numDoc);
        Task<bool> NumDocExisteAsync(string numDoc);
        Task DesactivarEquiposAsync(int idCliente);
        Task<PagedResult<Cliente>> GetPageAsync(string? termino, int pagina, int tamanoPagina);
        Task<PagedResult<Cliente>> GetPageAsync(global::SGAT.Application.DTOs.Cliente.FiltroClientesDto filtro, CancellationToken cancellationToken);
    }
}
