using SGAT.Application.DTOs.Equipo;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Domain.Entities;

namespace SGAT.Application.Interfaces.Repositories;

public interface IEquipoRepository : IGenericRepository<Equipo>
{
    Task<PagedResult<EquipoListadoDto>> ListarAsync(string? termino, int pagina, CancellationToken ct);
    Task<PagedResult<EquipoListadoDto>> ListarAsync(string? termino, bool? activo, string? estadoServicio, int pagina, CancellationToken ct);
    Task<EquipoDetalleDto?> HojaDeVidaAsync(int id, int pagina, CancellationToken ct);
    Task<PagedResult<EquipoDto>> GetPageAsync(string? termino, string estado, int pagina, int tamano);
    Task<EquipoDto?> GetDetalleAsync(int id);
    Task<PagedResult<EquipoDto>> GetPorClienteAsync(int idCliente, int pagina, CancellationToken cancellationToken);
    Task<bool> SerialExisteAsync(string serial, int? exceptoId);
    Task<bool> TieneOrdenesAsync(int id);
    Task<bool> RelacionesValidasAsync(ValidarRelacionesEquipoDto relaciones);
    Task<IReadOnlyList<OpcionEquipoDto>> BuscarClientesAsync(string termino);
    Task<IReadOnlyList<OpcionEquipoDto>> GetMarcasAsync(int? actual);
    Task<IReadOnlyList<OpcionEquipoDto>> GetCategoriasAsync(int? actual);
}
