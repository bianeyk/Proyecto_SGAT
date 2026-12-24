using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories
{
    public class FacturaRepository : GenericRepository<Factura>, IFacturaRepository
    {
        private const string Prefijo = "FAC-";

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
                .Include(f => f.Detalles)
                    .ThenInclude(d => d.LoteProducto)
                .Include(f => f.Detalles)
                    .ThenInclude(d => d.GarantiasCliente)
                .Include(f => f.PagosCartera)
                .FirstOrDefaultAsync(f => f.IdFactura == id);
        }

        public async Task<IReadOnlyList<Factura>> VigentesDeOrdenAsync(int idOrden, CancellationToken cancellationToken) =>
            await _dbSet.DeOrden(idOrden).Where(f => f.Estado != EstadoFacturaEnum.ANULADA)
                .Include(f => f.Detalles).ThenInclude(d => d.GarantiasCliente)
                .OrderBy(f => f.IdFactura).ToListAsync(cancellationToken);

        public Task<IReadOnlyList<PlazoProductoDto>> PlazosAsync(
            IReadOnlyCollection<int> productos, CancellationToken cancellationToken) =>
            _context.PlazosDeProductosAsync(productos, cancellationToken);

        public Task<bool> TieneReclamacionesAsync(int id, CancellationToken cancellationToken) =>
            _dbSet.AnyAsync(f => f.IdFactura == id
                && (_context.SolicitudesGarantia.Any(s => s.FacturaDetalle!.IdFactura == id
                        || s.GarantiaCliente!.FacturaDetalle!.IdFactura == id
                        || (f.IdOrdenServicio != null && s.IdOrdenServicioOrigen == f.IdOrdenServicio))
                    || _context.GarantiasCliente.Any(g => g.FacturaDetalle!.IdFactura == id
                        && _context.OrdenesServicio.Any(o => o.IdGarantiaCliente == g.IdGarantiaCliente))), cancellationToken);

        public Task<int> GarantiaDiasGuardadaAsync(int id, CancellationToken cancellationToken) =>
            _dbSet.AsNoTracking().Where(f => f.IdFactura == id).Select(f => f.GarantiaDias).SingleAsync(cancellationToken);

        public Task<int?> DiasGarantiaAnuladaAsync(int idOrden, CancellationToken cancellationToken) =>
            _context.GarantiasCliente.AsNoTracking()
                .Where(g => g.IdOrdenServicioOrigen == idOrden && g.Estado == EstadoGarantiaEnum.ANULADA
                    && g.FacturaDetalle!.Factura.Estado == EstadoFacturaEnum.ANULADA)
                .OrderByDescending(g => g.IdGarantiaCliente).Select(g => (int?)g.GarantiaDias).FirstOrDefaultAsync(cancellationToken);

        public async Task<string> GenerarNumeroFacturaAsync()
        {
            // Desde el mayor número y no desde el conteo: al eliminar una factura, el conteo repetía uno existente.
            return $"{Prefijo}{await MayorNumeroAsync() + 1:D6}";
        }

        public async Task<bool> TieneUltimoNumeroAsync(string numeroFactura) =>
            numeroFactura.StartsWith(Prefijo) && Consecutivo(numeroFactura) == await MayorNumeroAsync();

        private async Task<int> MayorNumeroAsync() =>
            (await _dbSet.Where(f => f.NumeroFactura.StartsWith(Prefijo)).Select(f => f.NumeroFactura).ToListAsync())
                .Select(Consecutivo).DefaultIfEmpty().Max();

        private static int Consecutivo(string numeroFactura) =>
            int.TryParse(numeroFactura[Prefijo.Length..], out var valor) ? valor : 0;

        public async Task<IReadOnlyList<Factura>> GetTodasConDetallesAsync(CancellationToken cancellationToken) =>
            await _dbSet.AsNoTracking()
                .Include(f => f.Cliente)
                .Include(f => f.OrdenServicio)
                .Include(f => f.Detalles).ThenInclude(d => d.GarantiasCliente)
                .Include(f => f.PagosCartera)
                .OrderByDescending(f => f.FechaFactura)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Cliente>> GetClientesActivosAsync(CancellationToken cancellationToken) =>
            await _context.Clientes.AsNoTracking().Where(c => c.Activo)
                .OrderBy(c => c.Nombre).ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<Producto>> GetProductosActivosAsync(CancellationToken cancellationToken) =>
            await _context.Productos.AsNoTracking().Where(p => p.Activo
                    && p.Lotes.Any(l => l.EsIndividualizado && l.Estado == EstadoLoteProductoEnum.DISPONIBLE))
                .OrderBy(p => p.Nombre).ToListAsync(cancellationToken);

        public Task<Cliente?> GetClienteActivoAsync(int idCliente, CancellationToken cancellationToken) =>
            _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.IdCliente == idCliente && c.Activo, cancellationToken);

        public void RetirarDetalles(Factura factura) =>
            _context.FacturaDetalles.RemoveRange(factura.Detalles);

        public Task<Producto?> GetProductoActivoAsync(int idProducto, CancellationToken cancellationToken) =>
            _context.Productos.AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdProducto == idProducto && p.Activo, cancellationToken);

        public Task<LoteProducto?> GetLoteAsync(int idLoteProducto, CancellationToken cancellationToken) =>
            _context.LotesProducto.AsNoTracking()
                .FirstOrDefaultAsync(l => l.IdLoteProducto == idLoteProducto, cancellationToken);

        public async Task PersistirAsync(Factura factura, CancellationToken cancellationToken)
        {
            if (factura.IdFactura == 0) await _dbSet.AddAsync(factura, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
