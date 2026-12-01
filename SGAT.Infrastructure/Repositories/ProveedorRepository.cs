using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Proveedor;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.Application.Constants;

namespace SGAT.Infrastructure.Repositories
{
    public class ProveedorRepository
        : GenericRepository<Proveedor>, IProveedorRepository
    {
        public ProveedorRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Proveedor?> GetByNitAsync(string nit)
        {
            return await _dbSet
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Nit == nit);
        }

        public async Task<bool> NitExisteAsync(string nit)
        {
            return await _dbSet
                .AnyAsync(p => p.Nit == nit);
        }

        public async Task<PagedResult<Proveedor>> GetPageAsync(ProveedorFiltroDto filtro)
        {
            ArgumentNullException.ThrowIfNull(filtro);

            // Limitar los parámetros de paginación.
            var pagina = PaginacionProveedor.NormalizarPagina(filtro.Pagina);

            var tamanoPagina = PaginacionProveedor.NormalizarTamano(filtro.TamanoPagina);

            // Validar los límites de búsqueda.
            if (filtro.Termino is not null && filtro.Termino.Length > PaginacionProveedor.MaxLongitudBusqueda)
            {
                throw new ArgumentException(
                    $"El término de búsqueda no puede superar " +
                    $"los {PaginacionProveedor.MaxLongitudBusqueda} caracteres.");
            }

            if (filtro.Termino is not null && filtro.Termino.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "El término de búsqueda contiene " +
                    "caracteres no permitidos.");
            }

            var termino = filtro.Termino?.Trim();

            if (!string.IsNullOrWhiteSpace(termino) &&
                termino.Length <
                PaginacionProveedor.MinLongitudBusqueda)
            {
                throw new ArgumentException(
                    $"El término de búsqueda debe contener " +
                    $"al menos {PaginacionProveedor.MinLongitudBusqueda} caracteres.");
            }

            // Consulta base de solo lectura.
            var query = _dbSet.AsNoTracking().AsQueryable();

            // Contadores globales.
            var resumen = await query.GroupBy(_ => 1).Select(g => new
                {
                    Total = g.Count(),
                    Activos = g.Count(p => p.Activo)
                })
                .FirstOrDefaultAsync();

            var totalGlobal = resumen?.Total ?? 0;
            var activos = resumen?.Activos ?? 0;

            // Filtro por nombre o identificación.
            if (!string.IsNullOrWhiteSpace(termino))
            {
                var nitBusqueda = termino.ToUpperInvariant();

                query = query.Where(p =>
                    p.Nombre.StartsWith(termino)
                    || p.Nit.StartsWith(nitBusqueda));
            }

            // Filtro por estado.
            if (filtro.Activo.HasValue)
            {
                query = query.Where(p =>
                    p.Activo == filtro.Activo.Value);
            }

            // Total de registros que cumplen los filtros.
            var totalFiltrado = await query.CountAsync();

            // Paginación directamente en SQL Server.
            var items = await query
                .OrderBy(p => p.Nombre)
                .ThenBy(p => p.IdProveedor)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            return new PagedResult<Proveedor>
            {
                Items = items,
                TotalCount = totalFiltrado,
                ActiveCount = activos,
                InactiveCount = totalGlobal - activos
            };
        }
    }
}