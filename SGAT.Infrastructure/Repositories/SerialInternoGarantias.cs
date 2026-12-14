using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class SerialInternoGarantias(ApplicationDbContext context) : ISerialInternoGarantias
{
    public async Task<IReadOnlyList<string>> GenerarVariosAsync(int cantidad, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cantidad, 1);
        var transaccion = context.Database.CurrentTransaction
            ?? throw new InvalidOperationException("La asignación del serial requiere una transacción activa.");
        var seriales = new List<string>(cantidad);
        while (seriales.Count < cantidad)
        {
            var faltan = cantidad - seriales.Count;
            var primero = await ReservarRangoAsync(transaccion, faltan, cancellationToken);
            var nuevos = Enumerable.Range(0, faltan)
                .Select(i => "SGAT-" + (primero + i).ToString("D12", CultureInfo.InvariantCulture)).ToList();
            var usados = await context.LotesProducto.AsNoTracking().Where(l => l.Serial != null && nuevos.Contains(l.Serial))
                .Select(l => l.Serial!).ToListAsync(cancellationToken);
            seriales.AddRange(nuevos.Except(usados));
        }
        return seriales;
    }

    private async Task<long> ReservarRangoAsync(
        IDbContextTransaction transaccion, int cantidad, CancellationToken cancellationToken)
    {
        await using var comando = context.Database.GetDbConnection().CreateCommand();
        comando.Transaction = transaccion.GetDbTransaction();
        comando.CommandText = "DECLARE @primero sql_variant; EXEC sys.sp_sequence_get_range "
            + "@sequence_name = N'dbo.SerialLoteProducto', @range_size = @cantidad, @range_first_value = @primero OUTPUT; "
            + "SELECT CONVERT(bigint, @primero);";
        var parametro = comando.CreateParameter();
        parametro.ParameterName = "@cantidad";
        parametro.Value = (long)cantidad;
        comando.Parameters.Add(parametro);
        return await comando.ExecuteScalarAsync(cancellationToken) is long primero
            ? primero
            : throw new InvalidOperationException("No se pudo reservar un serial de la secuencia.");
    }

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
