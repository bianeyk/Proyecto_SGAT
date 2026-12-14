using SGAT.Application.DTOs.Cartera;
using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

public interface ICarteraService
{
    Task<CarteraDto> ConsultarAsync(string? cliente, int pagina, CancellationToken cancellationToken = default);
    Task<CarteraClienteDto?> ClienteAsync(int idCliente, CancellationToken cancellationToken = default);
    Task<CuentaOrdenDto?> OrdenAsync(int idOrden, CancellationToken cancellationToken = default);

    Task RegistrarPagoAsync(RegistrarPagoDto dto, string idUsuario, CancellationToken cancellationToken = default);
    Task AutorizarCreditoAsync(int idOrden, AutorizarCreditoDto dto, string idUsuario, CancellationToken cancellationToken = default);
    // Solo antes de entregar el equipo.
    Task RetirarCreditoAsync(int idOrden, string? motivo, string idUsuario, CancellationToken cancellationToken = default);
    Task CambiarVencimientoOrdenAsync(int idOrden, CambiarVencimientoDto dto, string idUsuario, CancellationToken cancellationToken = default);
    Task CambiarVencimientoFacturaAsync(int idFactura, CambiarVencimientoDto dto, string idUsuario, CancellationToken cancellationToken = default);
}
