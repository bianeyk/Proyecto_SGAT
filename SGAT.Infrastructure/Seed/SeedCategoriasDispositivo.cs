using System.Data;
using Microsoft.EntityFrameworkCore;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Seed;

public static class SeedCategoriasDispositivo
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (!await context.CategoriasDispositivo.AnyAsync(cancellationToken))
        {
            string[] nombres = ["Portátil", "PC de Escritorio", "Todo en Uno", "Impresora", "Monitor"];
            context.CategoriasDispositivo.AddRange(nombres.Select(n => new CategoriaDispositivo { Nombre = n, Activo = true }));
            await context.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
