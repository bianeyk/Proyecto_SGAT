using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Paginacion;

namespace SGAT.Application.Interfaces.Services;

public interface ICompraService
{
    Task<PagedResult<CompraResumenDto>> ConsultarAsync(FiltroComprasDto filtro, CancellationToken cancellationToken = default);
    Task<CompraDetalleDto?> DetalleAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OpcionCompraDto>> ProveedoresAsync(bool soloActivos, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OpcionCompraDto>> ProductosAsync(CancellationToken cancellationToken = default);
    // Registra la compra y recibe sus unidades en un solo paso. Devuelve su número.
    Task AnularAsync(AnularCompraDto dto, string idUsuario, CancellationToken cancellationToken = default);
    Task<int> RegistrarAsync(RegistrarCompraDto dto, string idUsuario, CancellationToken cancellationToken = default);
}
