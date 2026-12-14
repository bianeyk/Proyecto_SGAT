using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface ICoberturasOrdenRepository
{
    Task<OrdenServicio?> ObtenerAsync(int idOrden, CancellationToken cancellationToken);
    // Las que nacieron con la entrega de la orden y no están anuladas. Sin las sustituciones posteriores.
    Task<IReadOnlyList<GarantiaCliente>> OriginalesAsync(int idOrden, CancellationToken cancellationToken);
    void Agregar(GarantiaCliente garantia);
}
