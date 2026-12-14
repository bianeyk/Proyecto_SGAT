namespace SGAT.Application.Interfaces.Services;

// Garantías de lo que el cliente recibe con una orden (RF-FAC-07, RF-GCL-01, RF-GCL-02).
// No guarda: quien la llama lo hace en su misma transacción, con el bloqueo de la orden.
public interface ICoberturasOrden
{
    Task IniciarAsync(int idOrden, DateTime fechaEntrega, CancellationToken cancellationToken);
}
