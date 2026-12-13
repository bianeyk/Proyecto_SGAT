using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Repositories;

public interface IVinculoOrdenFacturaRepository
{
    Task<IReadOnlyList<OrdenFacturableDto>> ConsultarFacturablesAsync(CancellationToken cancellationToken);
    Task<SituacionOrdenFacturaDto?> ConsultarSituacionAsync(int idOrden, CancellationToken cancellationToken);
    Task<FacturaGuardadaDto?> ConsultarFacturaAsync(int idFactura, CancellationToken cancellationToken);
    // Deja la nota en el historial de la orden con el estado que tiene en ese momento.
    Task AnotarAsync(int idOrden, string nota, string usuario, DateTime fecha, CancellationToken cancellationToken);
}
