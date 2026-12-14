using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Servicio;

namespace SGAT.Application.Interfaces.Services;

public interface ICatalogoServiciosService
{
    Task<PagedResult<ServicioDto>> BuscarAsync(string? termino, int pagina, CancellationToken cancellationToken);
    Task<ServicioDto?> ObtenerAsync(int id, CancellationToken cancellationToken);
    // Con id cero lo crea.
    Task GuardarAsync(int id, GuardarServicioDto dto, CancellationToken cancellationToken);
    Task CambiarEstadoAsync(int id, CancellationToken cancellationToken);
}
