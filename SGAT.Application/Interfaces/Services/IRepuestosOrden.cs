using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Services;

// Une los repuestos de una orden con sus unidades reales.
// Los cambios van dentro de la transacción de quien llama, que ya bloqueó la orden y comprobó el permiso.
public interface IRepuestosOrden
{
    Task<IReadOnlyList<RepuestoOrdenDto>> ConsultarAsync(int idOrden, CancellationToken cancellationToken);
    Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarAsync(string? termino, CancellationToken cancellationToken);
    Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesAsync(int idProducto, CancellationToken cancellationToken);
    Task<bool> YaReservadoAsync(ReservarRepuestoDto dto, CancellationToken cancellationToken);
    // Los dos devuelven el texto para el historial.
    Task<string> ReservarAsync(ReservarRepuestoDto dto, OrdenServicio orden, string usuario, CancellationToken cancellationToken);
    Task<string> CambiarAsync(CambiarRepuestoDto dto, OrdenServicio orden, string usuario, CancellationToken cancellationToken);
    // Devuelve un texto por cada plazo que cambió.
    Task<IReadOnlyList<string>> AjustarGarantiasAsync(int idOrden, IReadOnlyList<PlazoRepuestoDto> plazos, CancellationToken cancellationToken);
    Task ExigirSinReservasAsync(int idOrden, CancellationToken cancellationToken);
    // Lo instalado sale del inventario al entregar el equipo, no antes (RF-INV-08).
    Task EntregarAsync(OrdenServicio orden, string usuario, CancellationToken cancellationToken);
}
