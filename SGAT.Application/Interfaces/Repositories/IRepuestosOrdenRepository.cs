using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Interfaces.Repositories;

public interface IRepuestosOrdenRepository
{
    Task<IReadOnlyList<RepuestoOrdenDto>> ConsultarAsync(int idOrden, CancellationToken cancellationToken);
    // Productos activos con unidades disponibles.
    Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarAsync(string termino, int maximo, CancellationToken cancellationToken);
    Task<OrdenServicioDetalleProducto?> ObtenerAsync(int idOrden, int idRepuesto, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrdenServicioDetalleProducto>> EnEstadoAsync(
        int idOrden, EstadoOrdenServicioProductoEnum estado, CancellationToken cancellationToken);
    Task<decimal> PrecioAsync(int idProducto, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlazoProductoDto>> PlazosAsync(IReadOnlyCollection<int> productos, CancellationToken cancellationToken);
    void Agregar(OrdenServicioDetalleProducto repuesto);
}
