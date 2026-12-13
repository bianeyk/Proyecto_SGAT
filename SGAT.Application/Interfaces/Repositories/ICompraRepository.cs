using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface ICompraRepository
{
    Task<PagedResult<CompraResumenDto>> ConsultarAsync(FiltroComprasDto filtro, CancellationToken cancellationToken);
    Task<CompraDetalleDto?> DetalleAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<OpcionCompraDto>> ProveedoresAsync(bool soloActivos, CancellationToken cancellationToken);
    Task<IReadOnlyList<OpcionCompraDto>> ProductosActivosAsync(CancellationToken cancellationToken);
    Task<bool> ProveedorActivoAsync(int idProveedor, CancellationToken cancellationToken);
    // Una compra anulada no cuenta: su documento y sus seriales se pueden volver a registrar.
    Task<bool> DocumentoExisteAsync(int idProveedor, string documento, CancellationToken cancellationToken);
    // El primer serial de fábrica que ya tenga una unidad del mismo producto.
    Task<string?> SerialFabricanteExistenteAsync(
        IReadOnlyCollection<(int IdProducto, string Serial)> seriales, CancellationToken cancellationToken);
    // La compra cuyas unidades entraron con esa operación, con sus líneas.
    Task<Compra?> DeOperacionAsync(Guid operacion, CancellationToken cancellationToken);
    Task AgregarAsync(Compra compra, CancellationToken cancellationToken);
}
