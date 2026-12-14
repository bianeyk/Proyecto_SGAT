using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Paginacion;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.Interfaces.Services
{
    public interface IOrdenServicioService
    {
        Task<PagedResult<OrdenServicioDto>> ConsultarAsync(FiltroOrdenDto filtro, CancellationToken cancellationToken = default);
        Task<OrdenServicioDto?> DetalleAsync(int id, CancellationToken cancellationToken = default);
        Task<OrdenServicioDto?> DetalleParaTecnicoAsync(int id, string idTecnico, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<OpcionOrdenDto>> EstadosAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<OpcionOrdenDto>> EquiposAsync(string termino, CancellationToken cancellationToken = default);
        Task ActualizarAsync(int id, EditarOrdenDto dto, CancellationToken cancellationToken = default);
        Task<IEnumerable<OrdenServicioDto>> GetTodasAsync();
        Task<OrdenServicioDto?> GetByIdAsync(int id);
        Task<IEnumerable<OrdenServicioDto>> GetByTecnicoAsync(string idUsuario);
        Task<OrdenServicioDto> CrearAsync(CrearOrdenServicioDto dto, string idUsuarioCrea);
        Task<bool> CambiarEstadoAsync(int id, CambiarEstadoDto dto, string idUsuario);
        Task DefinirGarantiaAsync(int id, DefinirGarantiaOrdenDto dto, string idUsuario);
        Task CerrarAsync(int id, string version, string idUsuario);
        Task ReasignarTecnicoAsync(int id, ReasignarTecnicoDto dto, string idUsuario);
        Task<IReadOnlyList<OpcionTecnicoDto>> TecnicosAsync(CancellationToken cancellationToken = default);
    }
}
