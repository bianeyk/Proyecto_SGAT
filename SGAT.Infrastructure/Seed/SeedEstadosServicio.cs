using Microsoft.EntityFrameworkCore;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Seed;

public static class SeedEstadosServicio
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync("""
            SET IDENTITY_INSERT dbo.EstadosServicio ON;
            INSERT INTO dbo.EstadosServicio (IdEstadoServicio, Nombre, Descripcion)
            SELECT v.IdEstadoServicio, v.Nombre, v.Descripcion
            FROM (VALUES
                (1, N'RECIBIDO', N'El equipo fue recibido y está pendiente de revisión.'),
                (2, N'DIAGNOSTICO', N'El técnico está identificando la causa de la falla.'),
                (3, N'EN_REPARACION', N'El técnico está reparando el equipo.'),
                (4, N'LISTO', N'El equipo está listo para entregar al cliente.'),
                (5, N'ENTREGADO', N'El equipo fue entregado al cliente.'),
                (6, N'CANCELADO', N'La orden fue cancelada y conserva su historial.'),
                (7, N'BODEGA', N'El equipo está guardado en custodia, pendiente de entrega.')
            ) v(IdEstadoServicio, Nombre, Descripcion)
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.EstadosServicio e
                WHERE e.IdEstadoServicio = v.IdEstadoServicio);
            SET IDENTITY_INSERT dbo.EstadosServicio OFF;
            """);
    }
}
