
using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Infrastructure.Repositories
{
    public class TecnicoRepository : ITecnicoRepository
    {
        private readonly ApplicationDbContext _context;

        public TecnicoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<OrdenServicio>> GetOrdenesAsync(
            int? estadoId = null,
            string? tecnicoId = null,
            bool incluirDisponibles = false,
            CancellationToken cancellationToken = default)
        {
            var query = _context.OrdenesServicio
                .AsNoTracking()
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.CategoriaDispositivo)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.Marca)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.EstadoServicio)
                .Include(o => o.EstadoServicio)
                .Include("GarantiaCliente.LoteProducto.Producto.Marca")
                .Include("GarantiaCliente.FacturaDetalle.Producto.Marca")
                .Include("GarantiaCliente.FacturaDetalle.LoteProducto.Producto.Marca")
                .Include(o => o.UsuarioCrea)
                .Include(o => o.DiagnosticoTecnico)
                .AsQueryable();

            if (estadoId.HasValue)
            {
                query = query.Where(o => o.IdEstadoServicio == estadoId.Value);
            }

            if (!string.IsNullOrWhiteSpace(tecnicoId))
            {
                // Las disponibles siguen la regla de TecnicoService.PuedeAutoasignarse.
                query = query.Where(o =>
                    (
                        o.DiagnosticoTecnico != null
                        && o.DiagnosticoTecnico.TecnicoId == tecnicoId
                    )
                    ||
                    (
                        incluirDisponibles
                        && o.DiagnosticoTecnico == null
                        && o.Equipo != null
                        && o.IdEstadoServicio == EstadosServicioSistema.Recibido
                        && o.FechaCierre == null
                        && o.FechaEntrega == null
                        && o.IdGarantiaCliente == null
                        && !_context.SolicitudesGarantia.Any(s =>
                            s.IdOrdenServicio == o.IdOrdenServicio
                            && s.IdTecnico != tecnicoId)
                        && (o.TipoAtencion == null
                            || o.TipoAtencion == TipoAtencionOrdenServicioEnum.SERVICIO_NORMAL)
                    ));
            }

            return await query
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync(cancellationToken);
        }

        public async Task<OrdenServicio?> GetDetalleOrdenAsync(
            int ordenId,
            CancellationToken cancellationToken = default)
        {
            return await _context.OrdenesServicio
                .AsNoTracking()
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.Cliente)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.CategoriaDispositivo)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.Marca)
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.EstadoServicio)
                .Include(o => o.EstadoServicio)
                .Include("GarantiaCliente.LoteProducto.Producto.Marca")
                .Include("GarantiaCliente.FacturaDetalle.Producto.Marca")
                .Include("GarantiaCliente.FacturaDetalle.LoteProducto.Producto.Marca")
                .Include("GarantiaCliente.FacturaDetalle.Factura.Cliente")
                .Include(o => o.UsuarioCrea)
                .Include(o => o.DiagnosticoTecnico)
                    .ThenInclude(d => d!.Tecnico)
                .Include(o => o.Bitacoras)
                .Include(o => o.HistorialesServicio)
                    .ThenInclude(h => h.Usuario)
                .Include(o => o.HistorialesServicio)
                    .ThenInclude(h => h.EstadoServicio)
                .AsSplitQuery()
                .FirstOrDefaultAsync(
                    o => o.IdOrdenServicio == ordenId,
                    cancellationToken);
        }

        public async Task<OrdenServicio?> GetOrdenParaActualizacionAsync(
            int ordenId,
            CancellationToken cancellationToken = default)
        {
            return await _context.OrdenesServicio
                .AsTracking()
                .Include(o => o.Equipo)
                    .ThenInclude(e => e!.EstadoServicio)
                .Include(o => o.EstadoServicio)
                .Include(o => o.DiagnosticoTecnico)
                .FirstOrDefaultAsync(
                    o => o.IdOrdenServicio == ordenId,
                    cancellationToken);
        }

        public async Task<DiagnosticoTecnico?> GetDiagnosticoPorOrdenIdAsync(
            int ordenId,
            CancellationToken cancellationToken = default)
        {
            return await _context.DiagnosticosTecnicos
                .Include(d => d.Orden)
                .FirstOrDefaultAsync(
                    d => d.OrdenId == ordenId,
                    cancellationToken);
        }

        public async Task AddDiagnosticoAsync(
            DiagnosticoTecnico diagnostico,
            CancellationToken cancellationToken = default)
        {
            await _context.DiagnosticosTecnicos
                .AddAsync(diagnostico, cancellationToken);
        }

        public void UpdateDiagnostico(
            DiagnosticoTecnico diagnostico)
        {
            _context.Entry(diagnostico).State =
                EntityState.Modified;
        }

        public async Task AddBitacoraAsync(
            BitacoraTecnica bitacora,
            CancellationToken cancellationToken = default)
        {
            await _context.BitacorasTecnicas
                .AddAsync(bitacora, cancellationToken);
        }

        public async Task AddHistorialAsync(
            HistorialServicio historial,
            CancellationToken cancellationToken = default)
        {
            await _context.HistorialServicios
                .AddAsync(historial, cancellationToken);
        }

        public Task<bool> EsAtencionVigenteAsync(
            OrdenServicio orden,
            CancellationToken cancellationToken = default)
        {
            return _context.OrdenesServicio
                .EsVigenteAsync(orden, cancellationToken);
        }

        public Task<string?> GetTecnicoGarantiaAsync(
            int ordenId,
            CancellationToken cancellationToken = default)
        {
            return _context.SolicitudesGarantia
                .AsNoTracking()
                .Where(s => s.IdOrdenServicio == ordenId)
                .Select(s => s.IdTecnico)
                .SingleOrDefaultAsync(cancellationToken);
        }

        public void UpdateOrden(OrdenServicio orden)
        {
            _context.Entry(orden).State =
                EntityState.Modified;
        }

        public async Task<bool> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context
                .SaveChangesAsync(cancellationToken) > 0;
        }
    }
}
