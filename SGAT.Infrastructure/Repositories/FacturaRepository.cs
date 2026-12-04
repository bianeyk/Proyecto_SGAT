using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories
{
    public class FacturaRepository : GenericRepository<Factura>, IFacturaRepository
    {
        public FacturaRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Factura?> GetByNumeroAsync(string numeroFactura)
        {
            return await _dbSet.FirstOrDefaultAsync(f => f.NumeroFactura == numeroFactura);
        }

        public async Task<bool> NumeroExisteAsync(string numeroFactura)
        {
            return await _dbSet.AnyAsync(f => f.NumeroFactura == numeroFactura);
        }

        public async Task<IEnumerable<Factura>> GetByClienteAsync(int idCliente)
        {
            return await _dbSet
                .Where(f => f.IdCliente == idCliente)
                .Include(f => f.Cliente)
                .Include(f => f.Usuario)
                .OrderByDescending(f => f.FechaFactura)
                .ToListAsync();
        }

        public async Task<IEnumerable<Factura>> GetPendientesAsync()
        {
            return await _dbSet
                .Where(f => f.Estado == EstadoFacturaEnum.PENDIENTE)
                .Include(f => f.Cliente)
                .Include(f => f.Usuario)
                .OrderByDescending(f => f.FechaFactura)
                .ToListAsync();
        }

        public async Task<Factura?> GetConDetallesAsync(int id)
        {
            return await _dbSet
                .Include(f => f.Cliente)
                .Include(f => f.OrdenServicio)
                .Include(f => f.Usuario)
                .Include(f => f.Detalles)
                    .ThenInclude(d => d.Producto)
                .Include(f => f.PagosCartera)
                .FirstOrDefaultAsync(f => f.IdFactura == id);
        }

        public async Task<string> GenerarNumeroFacturaAsync()
        {
            var count = await _dbSet.CountAsync();
            return $"FAC-{(count + 1):D6}";
        }

        public async Task<IReadOnlyList<Factura>> GetTodasConDetallesAsync(CancellationToken cancellationToken) =>
            await _dbSet.AsNoTracking()
                .Include(f => f.Cliente)
                .Include(f => f.Detalles)
                .OrderByDescending(f => f.FechaFactura)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Cliente>> GetClientesActivosAsync(CancellationToken cancellationToken) =>
            await _context.Clientes.AsNoTracking().Where(c => c.Activo)
                .OrderBy(c => c.Nombre).ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Producto>> GetProductosActivosAsync(CancellationToken cancellationToken) =>
            await _context.Productos.AsNoTracking().Where(p => p.Activo && p.StockActual > p.StockReservado)
                .OrderBy(p => p.Nombre).ToListAsync(cancellationToken);

        public Task<Cliente?> GetClienteActivoAsync(int idCliente, CancellationToken cancellationToken) =>
            _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.IdCliente == idCliente && c.Activo, cancellationToken);

        public async Task PersistirAsync(Factura factura, CancellationToken cancellationToken)
        {
            if (factura.IdFactura == 0) await _dbSet.AddAsync(factura, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
