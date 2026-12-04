using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Repositories;

public interface IInventarioGarantiasRepository
{
    Task<PagedResult<LoteGarantiasDto>> BuscarLotesAsync(
        FiltroLotesGarantiasDto filtro, CancellationToken cancellationToken = default);
    Task<LoteGarantiasDto?> ObtenerLoteAsync(int idLoteProducto, CancellationToken cancellationToken = default);
    Task<long> ConsultarDisponibilidadAsync(int idProducto, CancellationToken cancellationToken = default);
    Task<PagedResult<MovimientoGarantiasDto>> BuscarMovimientosAsync(
        FiltroMovimientosGarantiasDto filtro, CancellationToken cancellationToken = default);
    Task<MovimientoGarantiasDto?> ObtenerMovimientoDeOperacionAsync(
        Guid idOperacion, int numeroLinea, CancellationToken cancellationToken = default);
}
