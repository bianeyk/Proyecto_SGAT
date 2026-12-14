using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

internal static class PlazosProducto
{
    public static async Task<IReadOnlyList<PlazoProductoDto>> PlazosDeProductosAsync(
        this ApplicationDbContext context, IReadOnlyCollection<int> productos, CancellationToken cancellationToken) =>
        await context.Productos.AsNoTracking().Where(p => productos.Contains(p.IdProducto))
            .Select(p => new PlazoProductoDto(p.IdProducto, p.Condicion, p.GarantiaDias)).ToListAsync(cancellationToken);
}
