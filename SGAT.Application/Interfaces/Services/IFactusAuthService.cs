using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

public interface IFactusAuthService
{
    Task<RespuestaFactusDto> ObtenerTokenAsync(CancellationToken cancellationToken);
    Task<RespuestaFactusDto> RenovarTokenAsync(RenovarTokenFactusDto dto, CancellationToken cancellationToken);
}
