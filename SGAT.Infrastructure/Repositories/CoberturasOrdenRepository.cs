using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class CoberturasOrdenRepository(ApplicationDbContext context) : ICoberturasOrdenRepository
{
    public Task<OrdenServicio?> ObtenerAsync(int idOrden, CancellationToken cancellationToken) =>
        context.OrdenesServicio.SingleOrDefaultAsync(o => o.IdOrdenServicio == idOrden, cancellationToken);

    public async Task<IReadOnlyList<GarantiaCliente>> OriginalesAsync(int idOrden, CancellationToken cancellationToken) =>
        await context.GarantiasCliente.Where(g => g.IdOrdenServicioOrigen == idOrden
                && g.IdGarantiaClienteAnterior == null && g.Estado != EstadoGarantiaEnum.ANULADA)
            .OrderBy(g => g.IdGarantiaCliente).ToListAsync(cancellationToken);

    public void Agregar(GarantiaCliente garantia) => context.GarantiasCliente.Add(garantia);
}
