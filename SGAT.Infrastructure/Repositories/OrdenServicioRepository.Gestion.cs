using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public partial class OrdenServicioRepository
{
    private static readonly Expression<Func<OrdenServicio, OrdenServicioDto>> Proyeccion = o => new()
    {
        IdOrdenServicio = o.IdOrdenServicio,
        IdEquipo = o.IdEquipo,
        IdEstadoServicio = o.IdEstadoServicio,
        EstadoOrden = o.EstadoOrden,
        IdEstadoEquipo = o.Equipo == null ? null : o.Equipo.IdEstadoServicio,
        EsGarantia = o.IdGarantiaCliente.HasValue,
        Codigo = o.Codigo,
        Cliente = o.Equipo != null
            ? o.Equipo.Cliente.Nombre
            : o.GarantiaCliente == null ? "Cliente no disponible" : o.GarantiaCliente.FacturaDetalle!.Factura.Cliente.Nombre,
        Equipo = o.Equipo != null
            ? o.Equipo.Marca.Nombre + " " + o.Equipo.Modelo + " / " + o.Equipo.Serial
            : o.GarantiaCliente == null ? "Garantía de producto" : o.GarantiaCliente.FacturaDetalle!.Descripcion,
        Estado = o.EstadoServicio.Nombre,
        Prioridad = o.Prioridad.ToString(),
        CostoTotal = o.CostoTotal, FechaIngreso = o.FechaIngreso,
        ConCredito = o.ValorCredito != null, VenceCredito = o.FechaVencimientoCredito,
        FechaPrometida = o.FechaPrometida, FechaCierre = o.FechaCierre, FechaEntrega = o.FechaEntrega,
        FechaCierreAdministrativo = o.FechaCierreAdministrativo,
        GarantiaDias = o.GarantiaDias, Diagnostico = o.Diagnostico, Observaciones = o.Observaciones,
        TecnicoAsignado = o.DiagnosticoTecnico == null ? "" : o.DiagnosticoTecnico.Tecnico.NombreCompleto,
        IdTecnico = o.DiagnosticoTecnico == null ? null : o.DiagnosticoTecnico.TecnicoId,
        Version = Convert.ToBase64String(o.Version)
    };

    public async Task<PagedResult<OrdenServicioDto>> ConsultarAsync(FiltroOrdenDto filtro, CancellationToken cancellationToken)
    {
        var query = _dbSet.AsNoTracking();
        if (filtro.Estado.HasValue)
            query = query.Where(o => o.IdEstadoServicio == filtro.Estado);
        if (!string.IsNullOrEmpty(filtro.Termino))
            query = query.Where(o => o.Codigo.StartsWith(filtro.Termino) ||
                o.Equipo.Cliente.Nombre.StartsWith(filtro.Termino) ||
                o.Equipo.Modelo.StartsWith(filtro.Termino) ||
                (o.Equipo.Serial != null && o.Equipo.Serial.StartsWith(filtro.Termino)));
        return new PagedResult<OrdenServicioDto>
        {
            TotalCount = await query.CountAsync(cancellationToken),
            Items = await query.OrderByDescending(o => o.IdOrdenServicio)
                .Skip((Math.Clamp(filtro.Pagina, 1, 1000) - 1) * 25).Take(25)
                .Select(Proyeccion).ToListAsync(cancellationToken)
        };
    }

    public async Task<OrdenServicioDto?> DetalleAsync(int id, CancellationToken cancellationToken)
    {
        var orden = await _dbSet.AsNoTracking().Where(o => o.IdOrdenServicio == id)
            .Select(Proyeccion).SingleOrDefaultAsync(cancellationToken);
        if (orden is null) return null;
        orden.Historial = await _context.HistorialServicios.AsNoTracking()
            .Where(h => h.IdOrdenServicio == id).OrderByDescending(h => h.IdHistorialServicio)
            .Take(100).Select(h => new HistorialOrdenDto(h.CreatedAt, h.EstadoServicio.Nombre,
                h.Usuario.NombreCompleto == "" ? h.Usuario.UserName! : h.Usuario.NombreCompleto, h.Comentario, h.EstadoOrden)).ToListAsync(cancellationToken);
        return orden;
    }

    public Task<OrdenServicio?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        _dbSet.Include(o => o.Equipo)
            .ThenInclude(e => e.EstadoServicio)
            .Include(o => o.DiagnosticoTecnico)
            .SingleOrDefaultAsync(o => o.IdOrdenServicio == id, cancellationToken);

    public async Task<IReadOnlyList<OrdenServicioDto>> ListarAsync(string? usuario, CancellationToken cancellationToken)
    {
        var query = _dbSet.AsNoTracking();
        if (usuario is not null) query = query.Where(o => o.IdUsuarioCrea == usuario);
        return await query.OrderByDescending(o => o.IdOrdenServicio).Select(Proyeccion).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpcionOrdenDto>> EstadosAsync(CancellationToken cancellationToken) =>
        await _context.EstadosServicio.AsNoTracking().OrderBy(e => e.IdEstadoServicio)
            .Select(e => new OpcionOrdenDto(e.IdEstadoServicio, e.Nombre)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpcionOrdenDto>> EquiposAsync(string termino, CancellationToken cancellationToken) =>
        await _context.Equipos.AsNoTracking().Where(e => e.Activo && e.Cliente.Activo &&
            (e.Modelo.StartsWith(termino) || e.Cliente.Nombre.StartsWith(termino) ||
             (e.Serial != null && e.Serial.StartsWith(termino))))
            .OrderBy(e => e.IdEquipo).Take(20)
            .Select(e => new OpcionOrdenDto(e.IdEquipo,
                e.Cliente.Nombre + " — " + e.Marca.Nombre + " " + e.Modelo + " / " + e.Serial))
            .ToListAsync(cancellationToken);

    public Task<bool> EquipoActivoAsync(int id, CancellationToken cancellationToken) =>
        _context.Equipos.AnyAsync(e => e.IdEquipo == id && e.Activo && e.Cliente.Activo, cancellationToken);

    public Task<Equipo?> ObtenerEquipoAsync(int id, CancellationToken cancellationToken) =>
        _context.Equipos.SingleOrDefaultAsync(e => e.IdEquipo == id, cancellationToken);

    public Task<bool> TieneMovimientosAsync(int id, CancellationToken cancellationToken) =>
        _dbSet.AnyAsync(o => o.IdOrdenServicio == id && (o.Facturas.Any() ||
            o.PagosCartera.Any() || o.Abono != 0 || o.ValorCredito != null || o.DetallesProducto.Any(d =>
                d.Estado != EstadoOrdenServicioProductoEnum.CANCELADO
                && d.Estado != EstadoOrdenServicioProductoEnum.DEVUELTO)), cancellationToken);

    // Una orden sigue activa hasta su cierre administrativo, aunque el equipo ya se haya entregado.
    public Task<OrdenActivaDto?> OrdenActivaAsync(int idEquipo, CancellationToken cancellationToken) =>
        _dbSet.AsNoTracking().Where(o => o.IdEquipo == idEquipo && o.FechaCierreAdministrativo == null)
            .OrderBy(o => o.IdOrdenServicio).Select(o => new OrdenActivaDto(o.Codigo, o.FechaEntrega != null))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FacturaOrdenDto>> FacturasAsync(int id, CancellationToken cancellationToken) =>
        await _context.Facturas.AsNoTracking().DeOrden(id).OrderByDescending(f => f.IdFactura)
            .Select(f => new FacturaOrdenDto(f.IdFactura, f.NumeroFactura, f.Estado.ToString(), f.Subtotal, f.Total, f.SaldoPendiente))
            .ToListAsync(cancellationToken);

    public async Task<DatosCierreOrdenDto> DatosCierreAsync(int id, CancellationToken cancellationToken)
    {
        var reservas = await _context.OrdenServicioDetalleProductos.AnyAsync(p =>
            p.IdOrdenServicio == id && (p.Estado == EstadoOrdenServicioProductoEnum.RESERVADO
                || p.Estado == EstadoOrdenServicioProductoEnum.INSTALADO), cancellationToken)
            || await _context.FacturaDetalles.AnyAsync(d => d.Factura.IdOrdenServicio == id && d.Factura.Estado != EstadoFacturaEnum.ANULADA
                && d.LoteProducto != null && d.LoteProducto.Estado == EstadoLoteProductoEnum.RESERVADO, cancellationToken);
        var garantia = await _context.SolicitudesGarantia.AnyAsync(s =>
            s.IdOrdenServicio == id && s.Decision == CoberturaGarantiaEnum.APROBADA, cancellationToken);
        var facturas = await _context.Facturas.AsNoTracking()
            .Where(f => f.Estado != EstadoFacturaEnum.ANULADA && (f.IdOrdenServicio == id
                || f.Detalles.Any(d => d.OrdenServicioDetalle != null && d.OrdenServicioDetalle.IdOrdenServicio == id)))
            .Select(f => new FacturaCierreDto(f.NumeroFactura, f.SaldoPendiente,
                f.Estado == EstadoFacturaEnum.PAGADA && f.SaldoPendiente == 0))
            .ToListAsync(cancellationToken);
        var cobro = await _dbSet.AsNoTracking().Where(o => o.IdOrdenServicio == id)
            .Select(o => new
            {
                Pagado = o.PagosCartera.Where(p => p.IdFactura == null).Sum(p => (decimal?)p.Abono) ?? 0,
                ConCredito = o.ValorCredito != null
            }).SingleAsync(cancellationToken);
        return new(reservas, garantia, facturas, cobro.Pagado, cobro.ConCredito);
    }

    public Task<bool> TieneCobrablesAsync(int id, CancellationToken cancellationToken) =>
        _dbSet.AnyAsync(o => o.IdOrdenServicio == id && (o.Detalles.Any(d => d.Servicio.PrecioBase > 0)
            || (o.EstadoOrden == EstadoOrden.Finalizado && !o.Detalles.Any())
            || o.DetallesProducto.Any(p => p.PrecioUnitario > 0 && p.Estado == EstadoOrdenServicioProductoEnum.INSTALADO)), cancellationToken);

    public Task<bool> TieneRegistroTallerAsync(int id, string evento, CancellationToken cancellationToken) =>
        _context.Auditorias.AsNoTracking().DelTaller(id, evento).AnyAsync(cancellationToken);

    public Task<string?> UltimoRegistroTallerAsync(int id, string evento, CancellationToken cancellationToken) =>
        _context.Auditorias.AsNoTracking().DelTaller(id, evento).OrderByDescending(a => a.IdAuditoria)
            .Select(a => a.ValoresNuevos).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> EsAtencionVigenteAsync(OrdenServicio orden, CancellationToken cancellationToken) =>
        _dbSet.EsVigenteAsync(orden, cancellationToken);

    public async Task<IReadOnlyList<OpcionTecnicoDto>> TecnicosAsync(CancellationToken cancellationToken) =>
        await _context.TecnicosActivos().OrderBy(u => u.NombreCompleto)
            .Select(u => new OpcionTecnicoDto(u.Id, u.NombreCompleto)).ToListAsync(cancellationToken);

    public void RegistrarCambio(OrdenServicio orden, Auditoria registro)
    {
        _context.Entry(orden).State = EntityState.Modified;
        _context.Auditorias.Add(registro);
    }

    public async Task PersistirAsync(OrdenServicio orden, CancellationToken cancellationToken)
    {
        if (orden.IdOrdenServicio == 0) _dbSet.Add(orden);
        try { await _context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException ex)
        { throw new InvalidOperationException("La orden cambió. Recarga la página antes de guardar.", ex); }
        catch (DbUpdateException ex)
        { throw new InvalidOperationException("No se pudo guardar la orden. Verifica los datos y vuelve a intentarlo.", ex); }
    }
}
