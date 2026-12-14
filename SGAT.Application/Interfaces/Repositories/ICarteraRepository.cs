using SGAT.Application.DTOs.Cartera;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface ICarteraRepository
{
    Task<CuentaOrdenDto?> CuentaOrdenAsync(int idOrden, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventoCarteraDto>> EventosFacturaAsync(int idFactura, CancellationToken cancellationToken);
    Task<bool> TieneTrabajoRegistradoAsync(int idOrden, CancellationToken cancellationToken);

    // Solo con saldo. Sirve para los totales.
    Task<IReadOnlyList<OperacionCarteraDto>> AbiertasAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<OperacionCarteraDto>> SinFacturaAsync(int maximo, CancellationToken cancellationToken);
    Task<CarteraClienteDto?> ClienteAsync(int idCliente, CancellationToken cancellationToken);

    Task<IReadOnlyList<PagoCartera>> PagosSinFacturaAsync(int idOrden, CancellationToken cancellationToken);
    Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken);
    void Agregar(PagoCartera pago);
    void Agregar(Auditoria registro);
    Task GuardarAsync(CancellationToken cancellationToken);
}
