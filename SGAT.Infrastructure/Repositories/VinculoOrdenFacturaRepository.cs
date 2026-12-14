using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class VinculoOrdenFacturaRepository(ApplicationDbContext context) : IVinculoOrdenFacturaRepository
{
    // Sigue las mismas reglas que VinculoOrdenFactura.Impedimento.
    public async Task<IReadOnlyList<OrdenFacturableDto>> ConsultarFacturablesAsync(CancellationToken cancellationToken) =>
        await context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdGarantiaCliente == null && o.Equipo != null && o.Equipo.Cliente.Activo
                && o.IdEstadoServicio != EstadosServicioSistema.Cancelado && o.CostoTotal > 0
                && (o.EstadoOrden == EstadoOrden.Finalizado || o.EstadoOrden == EstadoOrden.NoReparable)
                && !context.Facturas.Any(f => f.Estado != EstadoFacturaEnum.ANULADA
                    && (f.IdOrdenServicio == o.IdOrdenServicio || f.Detalles.Any(d => d.OrdenServicioDetalle != null
                        && d.OrdenServicioDetalle.IdOrdenServicio == o.IdOrdenServicio)))
                && !context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == o.IdOrdenServicio
                    && s.Decision == CoberturaGarantiaEnum.APROBADA))
            .OrderByDescending(o => o.IdOrdenServicio)
            .Select(o => new OrdenFacturableDto(o.IdOrdenServicio, o.Codigo, o.Equipo!.IdCliente,
                o.Equipo.Marca.Nombre + " " + o.Equipo.Modelo, o.CostoTotal,
                o.PagosCartera.Where(p => p.IdFactura == null).Sum(p => (decimal?)p.Abono) ?? 0, o.FechaVencimientoCredito))
            .ToListAsync(cancellationToken);

    public Task<SituacionOrdenFacturaDto?> ConsultarSituacionAsync(int idOrden, CancellationToken cancellationToken) =>
        context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden)
            .Select(o => new SituacionOrdenFacturaDto(
                o.Codigo, o.Equipo == null ? null : o.Equipo.IdCliente, o.IdGarantiaCliente != null,
                o.IdEstadoServicio, o.EstadoOrden, o.FechaCierreAdministrativo != null,
                context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == idOrden
                    && s.Decision == CoberturaGarantiaEnum.APROBADA),
                context.Facturas.DeOrden(idOrden).Vigentes()
                    .OrderBy(f => f.IdFactura).Select(f => (int?)f.IdFactura).FirstOrDefault(),
                context.Facturas.DeOrden(idOrden).Vigentes()
                    .OrderBy(f => f.IdFactura).Select(f => f.NumeroFactura).FirstOrDefault(), o.FechaEntrega,
                o.CostoTotal, o.FechaVencimientoCredito))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<FacturaGuardadaDto?> ConsultarFacturaAsync(int idFactura, CancellationToken cancellationToken) =>
        context.Facturas.AsNoTracking().Where(f => f.IdFactura == idFactura)
            .Select(f => new FacturaGuardadaDto(f.IdOrdenServicio, f.Estado == EstadoFacturaEnum.ANULADA, f.PagosCartera.Count(),
                f.Detalles.SelectMany(d => d.GarantiasCliente).Count()))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task AnotarAsync(
        int idOrden, string nota, string usuario, DateTime fecha, CancellationToken cancellationToken)
    {
        var orden = await context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden)
            .Select(o => new { o.IdEstadoServicio, o.EstadoOrden }).SingleAsync(cancellationToken);
        context.HistorialServicios.Add(new HistorialServicio
        {
            IdOrdenServicio = idOrden, IdEstadoServicio = orden.IdEstadoServicio, EstadoOrden = orden.EstadoOrden,
            IdUsuario = usuario, Comentario = nota, CreatedAt = fecha
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
