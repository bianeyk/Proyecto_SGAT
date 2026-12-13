using SGAT.Application.DTOs.Factura;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface IPagosFacturaRepository
{
    Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken);
    Task<Factura?> CargarAsync(int idFactura, CancellationToken cancellationToken);
    void Agregar(Auditoria registro);
    Task GuardarAsync(CancellationToken cancellationToken);
}
