using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Repositories;

public interface IExistenciasRepository
{
    // Una garantía está por vencer si termina desde hoy y antes de limite.
    Task<PagedResult<ExistenciaProductoDto>> ConsultarAsync(
        FiltroExistenciasDto filtro, DateTime hoy, DateTime limite, CancellationToken cancellationToken);
    Task<ResumenExistenciasDto> ResumenAsync(DateTime hoy, DateTime limite, CancellationToken cancellationToken);
    Task<ExistenciaProductoDto?> ProductoAsync(int idProducto, DateTime hoy, DateTime limite, CancellationToken cancellationToken);
    Task<PagedResult<UnidadExistenciaDto>> UnidadesAsync(FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken);
    // Con sus movimientos, del más nuevo al más viejo.
    Task<UnidadInventarioDetalleDto?> UnidadAsync(int idLoteProducto, CancellationToken cancellationToken);
    Task<PagedResult<MovimientoExistenciaDto>> MovimientosAsync(FiltroProductoExistenciasDto filtro, CancellationToken cancellationToken);
}
