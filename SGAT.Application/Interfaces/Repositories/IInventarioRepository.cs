using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface IInventarioRepository
{
    Task<IReadOnlyList<int>> ProductosDeAsync(IReadOnlyCollection<int> unidades, CancellationToken cancellationToken);
    Task<IReadOnlyList<Producto>> CargarProductosAsync(IReadOnlyCollection<int> productos, CancellationToken cancellationToken);
    Task<IReadOnlyList<LoteProducto>> CargarUnidadesAsync(IReadOnlyCollection<int> unidades, CancellationToken cancellationToken);
    Task<SaldoUnidadesDto> ContarUnidadesAsync(int idProducto, CancellationToken cancellationToken);
    // De la más antigua a la más nueva.
    Task<IReadOnlyList<UnidadDisponibleDto>> DisponiblesAsync(int idProducto, CancellationToken cancellationToken);
    Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken);
    Task<IReadOnlyList<DetalleCompraDto>> DetallesCompraAsync(IReadOnlyCollection<int> detalles, CancellationToken cancellationToken);
    // La última reserva de cada unidad.
    Task<IReadOnlyList<ReservaUnidadDto>> ReservasDeAsync(IReadOnlyCollection<int> unidades, CancellationToken cancellationToken);
    // Los movimientos de una operación, en orden y con su unidad.
    Task<IReadOnlyList<MovimientoInventario>> MovimientosDeAsync(Guid operacion, CancellationToken cancellationToken);
    // El primer serial de fábrica que ya tenga una unidad propia que no esté dada de baja.
    Task<string?> SerialPropioAsync(int idProducto, IReadOnlyCollection<string> seriales, CancellationToken cancellationToken);
    void Agregar(MovimientoInventario movimiento);
    void Agregar(Auditoria registro);
    Task GuardarAsync(CancellationToken cancellationToken);
}
