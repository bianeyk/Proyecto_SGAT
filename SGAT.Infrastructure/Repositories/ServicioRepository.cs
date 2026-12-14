using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Servicio;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;

namespace SGAT.Infrastructure.Repositories;

public sealed class ServicioRepository(ApplicationDbContext context) : IServicioRepository
{
    private const int PorPagina = 25;

    public async Task<PagedResult<ServicioDto>> BuscarAsync(string? termino, int pagina, CancellationToken cancellationToken)
    {
        var consulta = context.Servicios.AsNoTracking();
        if (termino is not null) consulta = consulta.Where(s => s.Nombre.Contains(termino));
        return new PagedResult<ServicioDto>
        {
            TotalCount = await consulta.CountAsync(cancellationToken),
            Items = await Proyectar(consulta.OrderBy(s => s.Nombre).ThenBy(s => s.IdServicio)
                .Skip((pagina - 1) * PorPagina).Take(PorPagina)).ToListAsync(cancellationToken)
        };
    }

    public async Task<IReadOnlyList<ServicioDto>> ActivosAsync(CancellationToken cancellationToken) =>
        await Proyectar(context.Servicios.AsNoTracking().Where(s => s.Activo == true).OrderBy(s => s.Nombre)).ToListAsync(cancellationToken);

    private static IQueryable<ServicioDto> Proyectar(IQueryable<Servicio> servicios) =>
        servicios.Select(s => new ServicioDto(s.IdServicio, s.Nombre, s.DescripcionBase, s.PrecioBase, s.GarantiaDias, s.Activo == true));

    public Task<Servicio?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        context.Servicios.SingleOrDefaultAsync(s => s.IdServicio == id, cancellationToken);

    public Task<bool> NombreExisteAsync(string nombre, int idExcluido, CancellationToken cancellationToken) =>
        context.Servicios.AnyAsync(s => s.Nombre == nombre && s.IdServicio != idExcluido, cancellationToken);

    public void Agregar(Servicio servicio) => context.Servicios.Add(servicio);

    public Task GuardarAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<ServicioOrdenDto>> DeOrdenAsync(int idOrden, CancellationToken cancellationToken) =>
        await context.OrdenServicioDetalles.AsNoTracking().Where(d => d.IdOrdenServicio == idOrden)
            .OrderBy(d => d.IdOrdenServicioDetalle)
            .Select(d => new ServicioOrdenDto(d.IdOrdenServicioDetalle, d.IdServicio, d.Descripcion, d.Observacion,
                d.Servicio.PrecioBase, d.Servicio.GarantiaDias)).ToListAsync(cancellationToken);

    public Task<OrdenServicioDetalle?> ObtenerDeOrdenAsync(int idOrden, int idDetalle, CancellationToken cancellationToken) =>
        context.OrdenServicioDetalles.SingleOrDefaultAsync(
            d => d.IdOrdenServicio == idOrden && d.IdOrdenServicioDetalle == idDetalle, cancellationToken);

    public void Agregar(OrdenServicioDetalle detalle) => context.OrdenServicioDetalles.Add(detalle);

    public void Quitar(OrdenServicioDetalle detalle) => context.OrdenServicioDetalles.Remove(detalle);
}
