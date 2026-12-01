using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Proveedor;

namespace SGAT.Application.Interfaces.Services
{
    public interface IProveedorService
    {
        Task<ProveedorDto?> GetByIdAsync(int id);

        Task<ProveedorDto?> GetByNitAsync(string nit);

        Task<PagedResult<ProveedorDto>> GetPageAsync(ProveedorFiltroDto filtro);

        Task<ProveedorDto> CrearAsync(CrearProveedorDto dto);

        Task<ProveedorDto> ActualizarAsync(int id,ActualizarProveedorDto dto);

        Task ActivarAsync(int id);

        Task InactivarAsync(int id);
    }
}