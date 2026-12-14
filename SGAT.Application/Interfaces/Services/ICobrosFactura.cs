using SGAT.Application.DTOs.Factura;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Services;

// El dinero de una factura al guardarla. Se llama dentro de la transacción y con los bloqueos ya tomados.
public interface ICobrosFactura
{
    Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken);

    // Enlaza los pagos que ya tenía la orden, agrega el pago inicial, guarda la factura y deja el registro.
    Task AplicarAsync(Factura factura, CobroInicialDto cobro, Func<Task> persistir, CancellationToken cancellationToken);
}
