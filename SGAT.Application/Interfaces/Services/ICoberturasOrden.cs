using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Services;

// Garantías de lo que el cliente recibe con una orden (RF-GCL-01, RF-GCL-02). Nacen con la entrega, no con la factura.
// No guarda: quien la llama lo hace en su misma transacción, con el bloqueo de la orden.
public interface ICoberturasOrden
{
    Task IniciarAsync(OrdenServicio orden, bool cubiertaPorGarantia, CancellationToken cancellationToken);
    // Para la factura que llega después de la entrega o reemplaza a una anulada.
    Task VincularFacturaAsync(int idOrden, CancellationToken cancellationToken);
}
