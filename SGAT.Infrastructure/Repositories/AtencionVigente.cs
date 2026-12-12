using Microsoft.EntityFrameworkCore;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Repositories;

internal static class AtencionVigente
{
    // La atención vigente es la última del equipo, sin contar las canceladas después.
    public static async Task<bool> EsVigenteAsync(
        this IQueryable<OrdenServicio> ordenes, OrdenServicio orden, CancellationToken cancellationToken)
        => orden.IdEquipo.HasValue && !await ordenes.AsNoTracking().AnyAsync(o =>
            o.IdEquipo == orden.IdEquipo && o.IdOrdenServicio > orden.IdOrdenServicio
            && o.IdEstadoServicio != EstadosServicioSistema.Cancelado, cancellationToken);
}
