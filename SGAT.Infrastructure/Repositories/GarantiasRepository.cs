using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Services.Inventario;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class GarantiasRepository(ApplicationDbContext context) : IGarantiasRepository
{
    public Task<PagedResult<GarantiaProveedorResumenDto>> BuscarProveedorAsync(
        FiltroGarantiasProveedorDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = FiltrarProveedor(filtro).Select(g => new GarantiaProveedorResumenDto(
            g.IdGarantiaProveedor, g.IdProveedor, g.Proveedor.Nombre, g.IdLoteProducto,
            g.LoteProducto.IdProducto, g.LoteProducto.Producto.Nombre, g.LoteProducto.Serial,
            g.Estado, g.Origen, g.ReferenciaEnvio, g.FechaDeteccion, g.FechaEnvio, g.FechaCierre, g.Version));
        return PaginacionGarantias.ObtenerAsync(consulta, filtro.Pagina, cancellationToken);
    }

    public Task<GarantiaProveedorDetalleDto?> ObtenerProveedorAsync(int id, CancellationToken cancellationToken = default)
        => context.GarantiasProveedor.AsNoTracking().Where(g => g.IdGarantiaProveedor == id)
            .Select(g => new GarantiaProveedorDetalleDto(
                new GarantiaProveedorResumenDto(
                    g.IdGarantiaProveedor, g.IdProveedor, g.Proveedor.Nombre, g.IdLoteProducto,
                    g.LoteProducto.IdProducto, g.LoteProducto.Producto.Nombre, g.LoteProducto.Serial,
                    g.Estado, g.Origen, g.ReferenciaEnvio, g.FechaDeteccion, g.FechaEnvio, g.FechaCierre),
                g.Cantidad, g.IdGarantiaCliente, g.IdOrdenServicio, g.IdLoteProductoReemplazo,
                g.LoteProductoReemplazo != null ? g.LoteProductoReemplazo.Serial : null,
                g.TipoResolucion, g.DestinoFisico, g.MotivoReclamo, g.Observacion,
                g.JustificacionDeteccionRetrospectiva, g.FechaRegistro, g.FechaRespuesta, g.FechaRecepcion,
                g.FechaDestinoEfectivo, g.FechaUltimaModificacion, g.IdUsuarioRegistro, g.IdUsuarioEnvio,
                g.IdUsuarioCierre, new CostosGarantiaProveedorDto(
                    g.CostoEnvio, g.CostoRetorno, g.ValorRecuperado, g.ReferenciaDocumentoCompensacion), g.Version,
                g.IdSolicitudGarantia))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SustitucionGarantiaDto?> SustitucionDeUnidadAsync(int idLoteProducto, CancellationToken cancellationToken = default)
        => SustitucionesGarantia.DeUnidadAsync(context, idLoteProducto, cancellationToken);

    public Task<SustitucionGarantiaDto?> SustitucionDeSolicitudAsync(int idSolicitud, CancellationToken cancellationToken = default)
        => SustitucionesGarantia.DeSolicitudAsync(context, idSolicitud, cancellationToken);

    public Task<bool> TieneReclamoAbiertoAsync(int idLoteProducto, CancellationToken cancellationToken = default)
        => context.GarantiasProveedor.AsNoTracking().Where(g => g.IdLoteProducto == idLoteProducto)
            .AnyAsync(ReclamosProveedor.Abierto, cancellationToken);

    public Task<PagedResult<CostoReclamoProveedorDto>> ConsultarCostosProveedorAsync(
        FiltroGarantiasProveedorDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = FiltrarProveedor(filtro).Select(g => new CostoReclamoProveedorDto(
            g.IdGarantiaProveedor, g.IdProveedor, g.IdLoteProducto,
            new CostosGarantiaProveedorDto(g.CostoEnvio, g.CostoRetorno, g.ValorRecuperado,
                g.ReferenciaDocumentoCompensacion)));
        return PaginacionGarantias.ObtenerAsync(consulta, filtro.Pagina, cancellationToken);
    }

    public Task<PagedResult<GarantiaClienteResumenDto>> BuscarClienteAsync(
        FiltroGarantiasClienteDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = ProyectarCliente(FiltrarCliente(filtro).OrderByDescending(g => g.IdGarantiaCliente));
        return PaginacionGarantias.ObtenerAsync(consulta, filtro.Pagina, cancellationToken);
    }

    public Task<GarantiaClienteDetalleDto?> ObtenerClienteAsync(int id, CancellationToken cancellationToken = default)
        => ProyectarDetalleCliente(context.GarantiasCliente.AsNoTracking().Where(g => g.IdGarantiaCliente == id))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<GarantiaClienteDetalleDto?> ObtenerRenovacionAsync(
        int idGarantiaAnterior, CancellationToken cancellationToken = default)
        => ProyectarDetalleCliente(context.GarantiasCliente.AsNoTracking()
                .Where(g => g.IdGarantiaClienteAnterior == idGarantiaAnterior))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<PagedResult<AtencionGarantiaResumenDto>> BuscarAtencionesAsync(
        FiltroAtencionesGarantiaDto filtro, CancellationToken cancellationToken = default)
    {
        var consulta = context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdGarantiaCliente == filtro.IdGarantiaCliente)
            .OrderByDescending(o => o.FechaIngreso).ThenByDescending(o => o.IdOrdenServicio)
            .Select(o => new AtencionGarantiaResumenDto(o.IdOrdenServicio, o.Codigo, o.TipoAtencion,
                o.CoberturaGarantia, o.EstadoOrden, o.FechaIngreso, o.FechaCierre, o.FechaEntrega,
                new CostosAtencionGarantiaDto(o.CostoManoObraInterna, o.CostoServicioExterno, o.OtrosCostosGarantia)));
        return PaginacionGarantias.ObtenerAsync(consulta, filtro.Pagina, cancellationToken);
    }

    public Task<AtencionGarantiaDetalleDto?> ObtenerAtencionAsync(
        int idOrdenServicio, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdOrdenServicio == idOrdenServicio && o.IdGarantiaCliente != null)
            .Select(o => new AtencionGarantiaDetalleDto(
                new AtencionGarantiaResumenDto(o.IdOrdenServicio, o.Codigo, o.TipoAtencion,
                    o.CoberturaGarantia, o.EstadoOrden, o.FechaIngreso, o.FechaCierre, o.FechaEntrega,
                    new CostosAtencionGarantiaDto(o.CostoManoObraInterna, o.CostoServicioExterno, o.OtrosCostosGarantia)),
                o.IdGarantiaCliente!.Value, o.IdEquipo, o.MotivoDecisionCobertura, o.IdUsuarioDecisionCobertura,
                o.FechaDecisionCobertura, o.FechaInicioSuspension, o.FechaFinSuspension, o.Version))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<PagedResult<SolicitudGarantiaResumenDto>> BuscarSolicitudesAsync(
        FiltroSolicitudesGarantiaDto filtro, CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.BuscarAsync(context, filtro, cancellationToken);

    public Task<SolicitudGarantiaDetalleDto?> ObtenerSolicitudAsync(int id, CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.ObtenerAsync(context, id, cancellationToken);

    public Task<IReadOnlyList<LineaFacturadaDto>> ConsultarLineasFacturaAsync(int idFactura, CancellationToken cancellationToken = default)
        => LineasFacturadas.ConsultarAsync(context, idFactura, cancellationToken);

    public Task<OrdenReclamableDto?> ConsultarOrdenReclamableAsync(int idOrden, CancellationToken cancellationToken = default)
        => OrigenesReclamacion.OrdenAsync(context, idOrden, cancellationToken);

    public async Task<OrigenReclamacionDto> BuscarOrigenAsync(string texto, CancellationToken cancellationToken = default)
        => new(await ProyectarCliente(context.GarantiasCliente.AsNoTracking().Where(g => g.Estado != EstadoGarantiaEnum.ANULADA
                && g.LoteProducto != null && (g.LoteProducto.Serial == texto || g.LoteProducto.SerialFabricante == texto))
                .OrderByDescending(g => g.IdGarantiaCliente).Take(OrigenesReclamacion.Maximo)).ToListAsync(cancellationToken),
            await OrigenesReclamacion.OrdenesAsync(context, texto, cancellationToken),
            await OrigenesReclamacion.FacturasAsync(context, texto, cancellationToken),
            await OrigenesReclamacion.ClientesAsync(context, texto, cancellationToken));

    public Task<ClienteReclamanteDto?> ConsultarReclamanteAsync(int idCliente, CancellationToken cancellationToken = default)
        => OrigenesReclamacion.ReclamanteAsync(context, idCliente, cancellationToken);

    public Task<IReadOnlyList<DeudaGarantiaDto>> ConsultarDeudaAsync(
        int? idFactura, int? idOrden, CancellationToken cancellationToken = default)
        => OrigenesReclamacion.DeudaAsync(context, idFactura, idOrden, cancellationToken);

    public Task<AvanceOrdenGarantiaDto?> ConsultarAvanceOrdenAsync(int idOrden, CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.AvanceOrdenAsync(context, idOrden, cancellationToken);

    public Task<IReadOnlyList<EventoGarantiaDto>> ConsultarEventosAsync(
        int idSolicitud, CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.EventosAsync(context, "SolicitudesGarantia", idSolicitud, cancellationToken);

    // Se compara el número del movimiento porque su fecha no guarda la fracción de segundo.
    public async Task<IReadOnlyList<int>> UnidadesNuevasDelReclamoAsync(int idReclamo, CancellationToken cancellationToken = default)
        => await (from reclamo in context.GarantiasProveedor.AsNoTracking()
                  where reclamo.IdGarantiaProveedor == idReclamo
                  from unidad in context.LotesProducto.AsNoTracking()
                  where unidad.IdProducto == reclamo.LoteProducto.IdProducto && unidad.EsIndividualizado
                      && unidad.IdLoteProducto != reclamo.IdLoteProducto && unidad.Estado != EstadoLoteProductoEnum.BAJA
                      && !context.GarantiasProveedor.Any(otro => otro.IdLoteProductoReemplazo == unidad.IdLoteProducto
                          && otro.IdGarantiaProveedor != idReclamo)
                  let ingreso = context.MovimientosInventario.Where(m => m.IdLoteProducto == unidad.IdLoteProducto)
                      .OrderBy(m => m.IdMovimientoInventario).FirstOrDefault()
                  where ingreso != null && ingreso.Tipo == TipoMovimientoEnum.INGRESO_PROPIO
                      && ingreso.Observacion!.StartsWith(UnidadesInventarioService.TextoReposicion)
                      && context.MovimientosInventario.Any(m => m.IdGarantiaProveedor == idReclamo
                          && m.Tipo == TipoMovimientoEnum.SALIDA_GARANTIA_PROVEEDOR
                          && m.IdMovimientoInventario < ingreso.IdMovimientoInventario)
                  orderby unidad.IdLoteProducto
                  select unidad.IdLoteProducto).ToListAsync(cancellationToken);

    public Task<IReadOnlyList<EventoGarantiaDto>> ConsultarEventosProveedorAsync(int idReclamo, CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.EventosAsync(context, nameof(GarantiaProveedor), idReclamo, cancellationToken);

    public Task<IReadOnlyList<TecnicoGarantiaDto>> ConsultarTecnicosAsync(CancellationToken cancellationToken = default)
        => SolicitudesGarantiaConsultas.TecnicosAsync(context, cancellationToken);

    public async Task<EconomiaOrdenGarantiaDto> ConsultarEconomiaOrdenAsync(int idOrdenServicio, CancellationToken ct = default)
    {
        var repuestos = await context.OrdenServicioDetalleProductos.AsNoTracking()
            .Where(p => p.IdOrdenServicio == idOrdenServicio && p.Estado == EstadoOrdenServicioProductoEnum.ENTREGADO)
            .GroupBy(p => p.IdLoteProducto).Select(p => new UnidadCostoGarantiaDto(p.Key, p.Sum(x => (long)x.Cantidad)))
            .ToListAsync(ct);
        var reemplazos = await context.GarantiasCliente.AsNoTracking()
            // Las que ya venían de esta orden se reemplazaron en otra atención: no son un costo de ella.
            .Where(g => g.IdOrdenServicioOrigen == idOrdenServicio && g.IdGarantiaClienteAnterior != null
                && g.GarantiaClienteAnterior!.IdOrdenServicioOrigen != idOrdenServicio)
            .Select(g => g.IdLoteProducto).ToListAsync(ct);
        var movimientos = await context.MovimientosInventario.AsNoTracking().Where(m => m.IdOrdenServicio == idOrdenServicio
            && (m.Tipo == TipoMovimientoEnum.CONSUMO_SERVICIO || m.Tipo == TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE))
            .Select(m => new MovimientoCostoGarantiaDto(m.IdLoteProducto, m.Tipo, m.Cantidad,
                m.CostoUnitarioAplicado, m.IdOperacion, m.NumeroLinea)).ToListAsync(ct);
        var proveedor = await context.GarantiasProveedor.AsNoTracking().Where(g => g.IdOrdenServicio == idOrdenServicio
            && g.Estado != EstadoGarantiaProveedorEnum.ANULADA)
            .Select(g => new CostosGarantiaProveedorDto(g.CostoEnvio, g.CostoRetorno,
                g.ValorRecuperado, g.ReferenciaDocumentoCompensacion)).ToListAsync(ct);
        return new(repuestos, reemplazos, movimientos, proveedor);
    }

    public Task<IReadOnlyList<SuspensionGarantiaDto>> ConsultarSuspensionesAsync(
        int idGarantiaCliente, CancellationToken cancellationToken = default)
        => ConsultarSuspensionesAsync([idGarantiaCliente], cancellationToken);

    public async Task<IReadOnlyList<SuspensionGarantiaDto>> ConsultarSuspensionesAsync(
        IReadOnlyCollection<int> idsGarantias, CancellationToken cancellationToken = default)
    {
        // Las atenciones antiguas se guardaron como órdenes; las nuevas, como solicitudes.
        var anteriores = await context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdGarantiaCliente.HasValue && idsGarantias.Contains(o.IdGarantiaCliente.Value)
                && o.FechaInicioSuspension != null)
            .Select(o => new SuspensionGarantiaDto(
                o.FechaInicioSuspension!.Value, o.FechaFinSuspension, o.CoberturaGarantia, o.IdGarantiaCliente!.Value))
            .ToListAsync(cancellationToken);
        var solicitudes = await context.SolicitudesGarantia.AsNoTracking()
            .Where(s => s.IdGarantiaCliente.HasValue && idsGarantias.Contains(s.IdGarantiaCliente.Value) && s.FechaInicioSuspension != null)
            .Select(s => new SuspensionGarantiaDto(
                s.FechaInicioSuspension!.Value, s.FechaFinSuspension, s.Decision, s.IdGarantiaCliente!.Value))
            .ToListAsync(cancellationToken);
        return [.. anteriores, .. solicitudes];
    }

    private IOrderedQueryable<GarantiaProveedor> FiltrarProveedor(FiltroGarantiasProveedorDto filtro)
    {
        var consulta = context.GarantiasProveedor.AsNoTracking().AsQueryable();
        if (filtro.IdProveedor is int proveedor)
            consulta = consulta.Where(g => g.IdProveedor == proveedor);
        if (filtro.IdProducto is int producto)
            consulta = consulta.Where(g => g.LoteProducto.IdProducto == producto);
        if (filtro.IdLoteProducto is int lote)
            consulta = consulta.Where(g => g.IdLoteProducto == lote);
        if (filtro.IdCliente is int cliente)
            consulta = consulta.Where(g => g.GarantiaCliente != null && (g.GarantiaCliente.FacturaDetalle != null
                ? g.GarantiaCliente.FacturaDetalle.Factura.IdCliente == cliente
                : g.GarantiaCliente.OrdenServicioOrigen != null
                    ? g.GarantiaCliente.OrdenServicioOrigen.Equipo!.IdCliente == cliente
                    : g.GarantiaCliente.SolicitudOrigen!.IdCliente == cliente));
        if (filtro.IdFactura is int factura)
            consulta = consulta.Where(g => g.GarantiaCliente != null
                && g.GarantiaCliente.FacturaDetalle!.IdFactura == factura);
        return FiltrarEnvioProveedor(consulta, filtro).OrderByDescending(g => g.IdGarantiaProveedor);
    }

    private static IQueryable<GarantiaProveedor> FiltrarEnvioProveedor(
        IQueryable<GarantiaProveedor> consulta, FiltroGarantiasProveedorDto filtro)
    {
        if (filtro.Estado is { } estado)
            consulta = consulta.Where(g => g.Estado == estado);
        if (filtro.ReferenciaEnvio is Guid envio)
            consulta = consulta.Where(g => g.ReferenciaEnvio == envio);
        if (filtro.DesdeDeteccion is DateTime desde)
            consulta = consulta.Where(g => g.FechaDeteccion >= desde);
        if (filtro.HastaDeteccionExclusiva is DateTime hasta)
            consulta = consulta.Where(g => g.FechaDeteccion < hasta);
        return consulta;
    }

    private IQueryable<GarantiaCliente> FiltrarCliente(FiltroGarantiasClienteDto filtro)
    {
        var consulta = context.GarantiasCliente.AsNoTracking().AsQueryable();
        if (filtro.IdCliente is int cliente)
            consulta = consulta.Where(g => g.FacturaDetalle != null ? g.FacturaDetalle.Factura.IdCliente == cliente
                : g.OrdenServicioOrigen != null ? g.OrdenServicioOrigen.Equipo!.IdCliente == cliente
                : g.SolicitudOrigen!.IdCliente == cliente);
        if (filtro.IdFactura is int factura)
            consulta = consulta.Where(g => g.FacturaDetalle!.IdFactura == factura);
        if (filtro.IdOrden is int orden)
            consulta = consulta.Where(g => g.IdOrdenServicioOrigen == orden);
        if (filtro.IdProducto is int producto)
            consulta = consulta.Where(g => g.LoteProducto != null
                ? g.LoteProducto.IdProducto == producto
                : g.IdGarantiaClienteAnterior == null && (g.FacturaDetalle!.IdProducto == producto ||
                    (g.FacturaDetalle.LoteProducto != null && g.FacturaDetalle.LoteProducto.IdProducto == producto)));
        if (filtro.Estado is { } estado)
            consulta = consulta.Where(g => g.Estado == estado);
        if (!string.IsNullOrWhiteSpace(filtro.Serial))
            consulta = consulta.Where(g => g.LoteProducto != null
                ? g.LoteProducto.Serial == filtro.Serial || g.LoteProducto.SerialFabricante == filtro.Serial
                : g.IdGarantiaClienteAnterior == null && g.FacturaDetalle!.LoteProducto != null
                    && (g.FacturaDetalle.LoteProducto.Serial == filtro.Serial
                        || g.FacturaDetalle.LoteProducto.SerialFabricante == filtro.Serial));
        return consulta;
    }

    private static IQueryable<GarantiaClienteResumenDto> ProyectarCliente(IQueryable<GarantiaCliente> consulta)
        => ProyectarClienteConOrigen(consulta).Select(g => g.Garantia);

    private static IQueryable<GarantiaClienteDetalleDto> ProyectarDetalleCliente(IQueryable<GarantiaCliente> consulta)
        => ProyectarClienteConOrigen(consulta).Select(g => new GarantiaClienteDetalleDto(
            g.Garantia, g.Origen.IdGarantiaClienteAnterior, g.Origen.IdOrdenServicioOrigen,
            g.Origen.FacturaDetalle == null ? g.Origen.IdOrdenServicioOrigen
                : g.Origen.FacturaDetalle.OrdenServicioDetalle != null
                    ? g.Origen.FacturaDetalle.OrdenServicioDetalle.IdOrdenServicio : g.Origen.FacturaDetalle.Factura.IdOrdenServicio,
            g.Origen.Observaciones,
            g.Origen.IdLoteProducto != null ? "PRODUCTO"
                : g.General ? "SERVICIO"
                : g.Origen.FacturaDetalle != null ? g.Origen.FacturaDetalle.Tipo
                : g.Origen.SolicitudOrigen!.IdEquipo != null ? "SERVICIO" : "PRODUCTO",
            g.Origen.FacturaDetalle == null && g.Origen.IdOrdenServicioOrigen == null ? g.Origen.SolicitudOrigen!.ReferenciaSoporte : null,
            g.Origen.FacturaDetalle == null && g.Origen.IdOrdenServicioOrigen == null ? g.Origen.SolicitudOrigen!.IdEquipo : null));

    private static IQueryable<ProyeccionCliente> ProyectarClienteConOrigen(IQueryable<GarantiaCliente> consulta)
        => consulta.Select(g => new ProyeccionCliente
        {
            Origen = g,
            // La del servicio de una orden. No describe una línea de la factura, aunque esté enlazada con ella.
            General = g.IdOrdenServicioOrigen != null && g.IdLoteProducto == null && g.NumeroUnidad == null && g.IdGarantiaClienteAnterior == null,
            Garantia = new GarantiaClienteResumenDto(g.IdGarantiaCliente,
                (g.FacturaDetalle != null ? (int?)g.FacturaDetalle.Factura.IdCliente
                    : g.OrdenServicioOrigen != null ? (int?)g.OrdenServicioOrigen.Equipo!.IdCliente
                    : g.SolicitudOrigen!.IdCliente) ?? 0,
                (int?)g.FacturaDetalle!.IdFactura, g.IdFacturaDetalle,
                g.LoteProducto != null && g.FacturaDetalle!.IdLoteProducto != g.IdLoteProducto ? g.LoteProducto.Producto.Nombre
                    : g.IdOrdenServicioOrigen != null && g.IdLoteProducto == null && g.NumeroUnidad == null && g.IdGarantiaClienteAnterior == null
                        ? "Servicio general de la orden " + g.OrdenServicioOrigen!.Codigo
                    : g.FacturaDetalle != null ? g.FacturaDetalle.Descripcion
                    : "Según el documento " + g.SolicitudOrigen!.ReferenciaSoporte,
                g.IdLoteProducto ?? (g.IdGarantiaClienteAnterior == null ? g.FacturaDetalle!.IdLoteProducto : null),
                g.LoteProducto != null ? g.LoteProducto.Serial :
                    g.IdGarantiaClienteAnterior == null && g.FacturaDetalle!.LoteProducto != null
                        ? g.FacturaDetalle.LoteProducto.Serial : null,
                g.LoteProducto != null ? g.LoteProducto.EsIndividualizado :
                    g.IdGarantiaClienteAnterior == null && g.FacturaDetalle != null && g.FacturaDetalle.Cantidad == 1
                    && g.FacturaDetalle.LoteProducto != null && g.FacturaDetalle.LoteProducto.EsIndividualizado,
                g.FechaInicio, g.GarantiaDias, g.FechaFinGarantia, g.Estado)
        });

    private sealed class ProyeccionCliente
    {
        public required GarantiaCliente Origen { get; init; }
        public required bool General { get; init; }
        public required GarantiaClienteResumenDto Garantia { get; init; }
    }
}
