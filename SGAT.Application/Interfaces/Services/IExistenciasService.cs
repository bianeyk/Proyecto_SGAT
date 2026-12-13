using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Services;

// Solo consulta. Los cambios de inventario pasan por IEscritorInventario.
public interface IExistenciasService
{
    Task<PagedResult<ExistenciaProductoDto>> ConsultarAsync(FiltroExistenciasDto filtro, CancellationToken cancellationToken = default);
    Task<ResumenExistenciasDto> ResumenAsync(CancellationToken cancellationToken = default);
    Task<ProductoExistenciasDto?> ProductoAsync(FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken = default);
}
