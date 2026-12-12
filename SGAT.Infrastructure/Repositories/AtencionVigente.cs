using Microsoft.EntityFrameworkCore;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Repositories;

internal static class AtencionVigente
{
    // Sigue activa hasta la entrega efectiva, también si fue cancelada y el equipo no se ha devuelto.
    public static IQueryable<OrdenServicio> SinEntregar(this IQueryable<OrdenServicio> ordenes) =>
        ordenes.Where(o => o.FechaEntrega == null && o.IdEstadoServicio != EstadosServicioSistema.Entregado);

    // La situación del equipo la mueve la primera atención que sigue activa. Las demás esperan su turno.
    // Una orden nueva o cancelada cede ante cualquier otra que esté en curso.
    public static async Task<bool> EsVigenteAsync(
        this IQueryable<OrdenServicio> ordenes, OrdenServicio orden, CancellationToken cancellationToken)
    {
        if (!orden.IdEquipo.HasValue) return false;
        var cede = orden.IdOrdenServicio == 0 || orden.IdEstadoServicio == EstadosServicioSistema.Cancelado;
        return !await ordenes.AsNoTracking().SinEntregar().AnyAsync(o =>
            o.IdEquipo == orden.IdEquipo && o.IdOrdenServicio != orden.IdOrdenServicio
            && o.IdEstadoServicio != EstadosServicioSistema.Cancelado
            && (cede || o.IdOrdenServicio < orden.IdOrdenServicio), cancellationToken);
    }
}
