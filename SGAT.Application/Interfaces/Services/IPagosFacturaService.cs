using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

public interface IPagosFacturaService
{
    Task<PagosFacturaDto?> ConsultarAsync(int idFactura, CancellationToken cancellationToken = default);
    Task RegistrarAsync(RegistrarPagoDto dto, string idUsuario, CancellationToken cancellationToken = default);
}
