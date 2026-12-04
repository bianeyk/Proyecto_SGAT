using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Infrastructure.Repositories;

internal static class PaginacionGarantias
{
    internal static async Task<PagedResult<T>> ObtenerAsync<T>(
        IQueryable<T> consultaOrdenada, PaginaGarantiasDto? pagina, CancellationToken cancellationToken)
    {
        var numero = Math.Clamp(pagina?.Pagina ?? PaginaGarantiasDto.Minima,
            PaginaGarantiasDto.Minima, PaginaGarantiasDto.Maxima);
        var tamano = Math.Clamp(pagina?.Tamano ?? PaginaGarantiasDto.TamanoPredeterminado,
            1, PaginaGarantiasDto.TamanoMaximo);
        var total = await consultaOrdenada.CountAsync(cancellationToken);
        var items = await consultaOrdenada.Skip((numero - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);

        return new PagedResult<T> { Items = items, TotalCount = total };
    }
}
