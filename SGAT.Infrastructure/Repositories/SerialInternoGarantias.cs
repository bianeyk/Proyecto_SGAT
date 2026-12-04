using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class SerialInternoGarantias(ApplicationDbContext context) : ISerialInternoGarantias
{
    public async Task<string> GenerarAsync(CancellationToken cancellationToken)
    {
        var transaccion = context.Database.CurrentTransaction
            ?? throw new InvalidOperationException("La asignación del serial requiere una transacción activa.");
        await using var comando = context.Database.GetDbConnection().CreateCommand();
        comando.Transaction = transaccion.GetDbTransaction();
        comando.CommandText = "SELECT NEXT VALUE FOR [dbo].[SerialLoteProducto];";

        string serial;
        do
        {
            var valor = await comando.ExecuteScalarAsync(cancellationToken);
            if (valor is not long siguiente)
                throw new InvalidOperationException("No se pudo reservar un serial de la secuencia.");
            serial = "SGAT-" + siguiente.ToString("D12", CultureInfo.InvariantCulture);
        } while (await context.LotesProducto.AsNoTracking().AnyAsync(l => l.Serial == serial, cancellationToken));
        return serial;
    }
}
