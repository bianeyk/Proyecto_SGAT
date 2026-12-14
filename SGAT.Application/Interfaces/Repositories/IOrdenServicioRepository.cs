using SGAT.Domain.Entities;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Paginacion;
using System;
using System.Collections.Generic;
using System.Text;

namespace SGAT.Application.Interfaces.Repositories
{
    public interface IOrdenServicioRepository : IGenericRepository<OrdenServicio>
    {
        Task<PagedResult<OrdenServicioDto>> ConsultarAsync(FiltroOrdenDto filtro, CancellationToken cancellationToken);
        Task<IReadOnlyList<OrdenServicioDto>> ListarAsync(string? usuario, CancellationToken cancellationToken);
        Task<OrdenServicioDto?> DetalleAsync(int id, CancellationToken cancellationToken);
        Task<OrdenServicio?> ObtenerAsync(int id, CancellationToken cancellationToken);
        Task<IReadOnlyList<OpcionOrdenDto>> EstadosAsync(CancellationToken cancellationToken);
        Task<IReadOnlyList<OpcionOrdenDto>> EquiposAsync(string termino, CancellationToken cancellationToken);
        Task<bool> EquipoActivoAsync(int id, CancellationToken cancellationToken);
        Task<Equipo?> ObtenerEquipoAsync(int id, CancellationToken cancellationToken);
        Task<bool> TieneMovimientosAsync(int id, CancellationToken cancellationToken);
        Task<OrdenActivaDto?> OrdenActivaAsync(int idEquipo, CancellationToken cancellationToken);
        Task<IReadOnlyList<FacturaOrdenDto>> FacturasAsync(int id, CancellationToken cancellationToken);
        Task<DatosCierreOrdenDto> DatosCierreAsync(int id, CancellationToken cancellationToken);
        // Repuestos instalados o servicios registrados que tienen precio.
        // Hay algo con precio, o se terminó sin decir qué servicio se hizo.
        Task<bool> TieneCobrablesAsync(int id, CancellationToken cancellationToken);
        Task<string?> UltimoRegistroTallerAsync(int id, string evento, CancellationToken cancellationToken);
        Task<bool> TieneRegistroTallerAsync(int id, string evento, CancellationToken cancellationToken);
        Task<bool> EsAtencionVigenteAsync(OrdenServicio orden, CancellationToken cancellationToken);
        Task<IReadOnlyList<OpcionTecnicoDto>> TecnicosAsync(CancellationToken cancellationToken);
        // Registra el cambio y renueva la versión de la orden, para que falle un avance técnico simultáneo.
        void RegistrarCambio(OrdenServicio orden, Auditoria registro);
        Task PersistirAsync(OrdenServicio orden, CancellationToken cancellationToken);
        Task<OrdenServicio?> GetByCodigoAsync(string codigo);
        Task<OrdenServicio?> GetConDetallesAsync(int id);
        Task<IEnumerable<OrdenServicio>> GetByClienteAsync(int idCliente);
        Task<IEnumerable<OrdenServicio>> GetByEstadoAsync(int idEstado);
        Task<IEnumerable<OrdenServicio>> GetByTecnicoAsync(string idUsuario);
        Task<string> GenerarCodigoAsync();

    }
}
