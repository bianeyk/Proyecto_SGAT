using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

// Reglas locales entre una factura y su orden. No conoce ni llama a Factus.
public interface IVinculoOrdenFactura
{
    Task<IReadOnlyList<OrdenFacturableDto>> FacturablesAsync(CancellationToken cancellationToken);
    Task ComprobarAsync(int idOrden, int idCliente, int idFactura, CancellationToken cancellationToken);
    Task ExigirAbiertaAsync(int idOrden, CancellationToken cancellationToken);

    // Comprueba y guarda en la misma transacción, con el bloqueo que comparten Órdenes, Taller y Garantías.
    Task GuardarAsync(int idOrden, int idCliente, int idFactura, string nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken);

    // Para anular o eliminar: solo exige que la orden no esté cerrada.
    Task RetirarAsync(int idOrden, string nota, string usuario, Func<Task> guardar, CancellationToken cancellationToken);
}
