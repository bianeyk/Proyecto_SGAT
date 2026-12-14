using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

// Reglas locales entre una factura y su orden. No conoce ni llama a Factus.
public interface IVinculoOrdenFactura
{
    Task<IReadOnlyList<OrdenFacturableDto>> FacturablesAsync(CancellationToken cancellationToken);
    Task ComprobarAsync(int idOrden, FacturaLeidaDto leida, CancellationToken cancellationToken);
    // El vencimiento del crédito de la orden, si tiene.
    Task<DateTime?> VencimientoAsync(int idOrden, CancellationToken cancellationToken);
    Task ExigirAbiertaAsync(int idOrden, CancellationToken cancellationToken);

    // Comprueba y guarda en la misma transacción, con el bloqueo que comparten Órdenes, Taller y Garantías.
    // La nota se arma al final, cuando la factura ya tiene número.
    Task GuardarAsync(int idOrden, FacturaLeidaDto leida, Func<string> nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken);

    // Factura sin orden. Si ya existe, comprueba que siga como se leyó.
    Task GuardarSinOrdenAsync(FacturaLeidaDto leida, Func<Task> guardar, CancellationToken cancellationToken);

    // Se toma justo antes de numerar, dentro de la transacción, para que dos facturas no reciban el mismo número.
    Task TomarNumeracionAsync();

    // El mismo bloqueo que toma Garantías al recibir una reclamación de cada cobertura.
    Task TomarGarantiasAsync(IEnumerable<int> garantias);

    // Para anular o eliminar: la orden no puede estar cerrada, salvo que su crédito respalde la deuda.
    Task RetirarAsync(int idOrden, FacturaLeidaDto leida, string nota, string usuario,
        Func<Task> guardar, CancellationToken cancellationToken);
}
