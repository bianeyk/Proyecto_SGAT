using Microsoft.EntityFrameworkCore;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Cliente;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories
{
    public class ClienteRepository : GenericRepository<Cliente>, IClienteRepository
    {
        public ClienteRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Cliente?> GetByNumDocAsync(string numDoc)
        {
            return await _dbSet.FirstOrDefaultAsync(c => c.NumDoc == numDoc);
        }

        public async Task<bool> NumDocExisteAsync(string numDoc)
        {
            return await _dbSet.AnyAsync(c => c.NumDoc == numDoc);
        }

        public async Task DesactivarEquiposAsync(int idCliente)
        {
            var equipos = await _context.Equipos
                .Where(e => e.IdCliente == idCliente && e.Activo)
                .ToListAsync();

            foreach (var equipo in equipos)
            {
                equipo.Activo = false;
                equipo.UpdatedAt = DateTime.Now;
            }
        }

        public Task<PagedResult<Cliente>> GetPageAsync(string? termino, int pagina, int tamanoPagina) =>
            GetPageAsync(new FiltroClientesDto { Termino = termino, Pagina = pagina, TamanoPagina = tamanoPagina }, default);

        public async Task<PagedResult<Cliente>> GetPageAsync(FiltroClientesDto filtro, CancellationToken cancellationToken)
        {
            var termino = filtro.Termino;
            // Se limitan ambos valores para evitar consultas excesivamente grandes
            // o desbordamientos al calcular el desplazamiento.
            var pagina = Math.Clamp(filtro.Pagina, 1, 10_000);
            var tamanoPagina = Math.Clamp(filtro.TamanoPagina, 1, 100);

            var query = _dbSet.AsNoTracking().AsQueryable();
            if (filtro.EsColaborador.HasValue)
                query = query.Where(c => c.EsColaborador == filtro.EsColaborador.Value);
            if (filtro.Activo.HasValue)
                query = query.Where(c => c.Activo == filtro.Activo.Value);
            if (!string.IsNullOrWhiteSpace(termino))
            {
                termino = termino.Trim();
                if (termino.Length < 2)
                    throw new ArgumentException(
                        "El término de búsqueda debe tener al menos 2 caracteres.");

                if (termino.Length > 100)
                    throw new ArgumentException("El término de búsqueda no puede superar los 100 caracteres.");

                query = query.Where(c => c.NumDoc.StartsWith(termino)
                    || c.Nombre.StartsWith(termino)
                    || (c.Email != null && c.Email.StartsWith(termino))
                    || (c.Telefono != null && c.Telefono.StartsWith(termino)));
            }

            // Un único agregado obtiene los contadores necesarios para la vista.
            var resumen = await query
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Activos = g.Count(c => c.Activo)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var total = resumen?.Total ?? 0;
            var activos = resumen?.Activos ?? 0;
            var items = await query
                .OrderBy(c => c.Nombre)
                .ThenBy(c => c.IdCliente)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return new PagedResult<Cliente>
            {
                Items = items,
                TotalCount = total,
                ActiveCount = activos,
                InactiveCount = total - activos
            };
        }
    }
}
