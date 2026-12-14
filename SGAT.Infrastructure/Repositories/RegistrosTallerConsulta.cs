using SGAT.Domain.Entities;

namespace SGAT.Infrastructure.Repositories;

internal static class RegistrosTallerConsulta
{
    public static IQueryable<Auditoria> DelTaller(this IQueryable<Auditoria> registros, int ordenId, string evento) =>
        registros.Where(a => a.Tabla == "OrdenesServicio" && a.Modulo == "Taller"
            && a.RegistroId == ordenId && a.Observacion == evento);
}
