using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories
{
    public partial class OrdenServicioRepository : GenericRepository<OrdenServicio>, IOrdenServicioRepository
    {
        public OrdenServicioRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<OrdenServicio?> GetByCodigoAsync(string codigo)
        {
            return await _dbSet.FirstOrDefaultAsync(o => o.Codigo == codigo);
        }

        public async Task<OrdenServicio?> GetConDetallesAsync(int id)
        {
            return await _dbSet
                .Include(o => o.Equipo)
                .Include(o => o.UsuarioCrea)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e.EstadoServicio)
                .Include(o => o.Detalles)
                .Include(o => o.DetallesProducto)
                    .ThenInclude(dp => dp.Producto)
                .Include(o => o.Facturas)
                .Include(o => o.HistorialesServicio)
                .Include(o => o.PagosCartera)
                .Include(o => o.DiagnosticoTecnico)
                .Include(o => o.Bitacoras)
                .FirstOrDefaultAsync(o => o.IdOrdenServicio == id);
        }

        public async Task<IEnumerable<OrdenServicio>> GetByClienteAsync(int idCliente)
        {
            return await _dbSet
                .Where(o => o.GarantiaCliente != null
                    ? o.GarantiaCliente.FacturaDetalle.Factura.IdCliente == idCliente
                    : o.Equipo != null && o.Equipo.IdCliente == idCliente)
                .Include(o => o.Equipo)
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();
        }

        public async Task<IEnumerable<OrdenServicio>> GetByEstadoAsync(int idEstado)
        {
            return await _dbSet
                .Where(o => o.Equipo.IdEstadoServicio == idEstado)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e.EstadoServicio)
                .Include(o => o.UsuarioCrea)
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();
        }

        public async Task<IEnumerable<OrdenServicio>> GetByTecnicoAsync(string idUsuario)
        {
            return await _dbSet
                .Where(o => o.IdUsuarioCrea == idUsuario)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e.EstadoServicio)
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();
        }

        public Task<string> GenerarCodigoAsync()
        {
            return Task.FromResult($"OS-{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12))}");
        }
    }
}
