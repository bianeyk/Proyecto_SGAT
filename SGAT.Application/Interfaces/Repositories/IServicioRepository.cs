using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Servicio;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface IServicioRepository
{
    Task<PagedResult<ServicioDto>> BuscarAsync(string? termino, int pagina, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServicioDto>> ActivosAsync(CancellationToken cancellationToken);
    Task<Servicio?> ObtenerAsync(int id, CancellationToken cancellationToken);
    Task<bool> NombreExisteAsync(string nombre, int idExcluido, CancellationToken cancellationToken);
    void Agregar(Servicio servicio);
    Task GuardarAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ServicioOrdenDto>> DeOrdenAsync(int idOrden, CancellationToken cancellationToken);
    Task<OrdenServicioDetalle?> ObtenerDeOrdenAsync(int idOrden, int idDetalle, CancellationToken cancellationToken);
    void Agregar(OrdenServicioDetalle detalle);
    void Quitar(OrdenServicioDetalle detalle);
}
