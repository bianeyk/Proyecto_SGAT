using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Services;

// Une la factura local con las unidades que vende. No conoce ni llama a Factus.
public interface IVentaUnidades
{
    Task<IReadOnlyList<UnidadDisponibleDto>> DisponiblesAsync(int idProducto, CancellationToken cancellationToken);
    Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken);

    // Dentro de la transacción activa: elige las unidades, guarda la factura con persistir y las reserva.
    Task ReservarAsync(Factura factura, ReservaVentaDto reserva, Func<Task> persistir, CancellationToken cancellationToken);

    // Dentro de la transacción activa: devuelve al stock lo que la factura tenía reservado.
    Task LiberarAsync(Factura factura, string usuario, CancellationToken cancellationToken);

    // La entrega es lo que descuenta el stock (RF-INV-08) y lo que inicia la garantía del cliente (RF-FAC-07).
    Task EntregarAsync(int idFactura, string usuario, CancellationToken cancellationToken);
}
