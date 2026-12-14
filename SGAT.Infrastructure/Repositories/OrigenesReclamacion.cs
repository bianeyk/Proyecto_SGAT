using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Constants;
using SGAT.Domain.Enums;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

// Dónde está lo que el cliente reclama: su orden, su factura o solo su nombre. GarantiasRepository lo expone.
internal static class OrigenesReclamacion
{
    public const int Maximo = 20;

    internal static async Task<OrdenReclamableDto?> OrdenAsync(
        ApplicationDbContext context, int idOrden, CancellationToken cancellationToken)
    {
        var orden = await context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden && o.Equipo != null)
            .Select(o => new
            {
                o.Codigo, o.Equipo!.IdCliente, Cliente = o.Equipo.Cliente.Nombre, o.FechaEntrega, o.GarantiaDias,
                Equipo = o.Equipo.Marca.Nombre + " " + o.Equipo.Modelo + " / " + o.Equipo.Serial,
                Entregada = o.FechaEntrega != null || o.IdEstadoServicio == EstadosServicioSistema.Entregado,
                Cancelada = o.IdEstadoServicio == EstadosServicioSistema.Cancelado || (o.EstadoOrden != EstadoOrden.Finalizado
                    && o.HistorialesServicio.Any(h => h.IdEstadoServicio == EstadosServicioSistema.Cancelado)),
                // Lo que no se reparó, o se reparó por garantía, no estrena garantía de servicio.
                ConTrabajo = o.EstadoOrden != EstadoOrden.NoReparable && o.IdGarantiaCliente == null
                    && !context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == idOrden && s.Decision == CoberturaGarantiaEnum.APROBADA),
                Facturado = context.FacturaDetalles.Where(d => d.Factura.Estado != EstadoFacturaEnum.ANULADA
                        && (d.Factura.IdOrdenServicio == idOrden || d.OrdenServicioDetalle!.IdOrdenServicio == idOrden))
                    .OrderByDescending(d => d.Tipo == "SERVICIO").ThenBy(d => d.IdFacturaDetalle)
                    .Select(d => new { d.IdFacturaDetalle, d.Factura.GarantiaDias }).FirstOrDefault(),
                Abierta = context.SolicitudesGarantia.Where(s => s.IdGarantiaCliente == null && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA
                        && (s.IdOrdenServicioOrigen == idOrden
                            || (s.FacturaDetalle!.Tipo == "SERVICIO" && s.FacturaDetalle.Factura.IdOrdenServicio == idOrden)))
                    .Select(s => (int?)s.IdSolicitudGarantia).FirstOrDefault()
            }).SingleOrDefaultAsync(cancellationToken);
        if (orden is null) return null;

        var garantias = await context.GarantiasCliente.AsNoTracking()
            .Where(g => g.IdOrdenServicioOrigen == idOrden && g.IdGarantiaClienteAnterior == null && g.Estado != EstadoGarantiaEnum.ANULADA
                && (g.IdLoteProducto != null || g.NumeroUnidad == null || g.FacturaDetalle!.Tipo == "SERVICIO"))
            .Select(g => new
            {
                g.IdGarantiaCliente, g.IdLoteProducto,
                Libre = g.Estado != EstadoGarantiaEnum.SUSTITUIDA && !context.SolicitudesGarantia.Any(s =>
                    s.IdGarantiaCliente == g.IdGarantiaCliente && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA)
            }).ToListAsync(cancellationToken);
        var repuestos = await context.OrdenServicioDetalleProductos.AsNoTracking()
            .Where(p => p.IdOrdenServicio == idOrden && p.Estado == EstadoOrdenServicioProductoEnum.ENTREGADO)
            .OrderBy(p => p.IdLoteProducto)
            .Select(p => new { p.IdLoteProducto, p.LoteProducto.Producto.Nombre, p.LoteProducto.Serial, p.LoteProducto.Producto.Condicion, p.GarantiaDias })
            .ToListAsync(cancellationToken);

        var diasFactura = orden.Facturado is { GarantiaDias: > 0 } f ? f.GarantiaDias : (int?)null;
        ConceptoReconocibleDto Concepto(string nombre, int? lote, CondicionProductoEnum? condicion, int? dias)
        {
            var suyas = garantias.Where(g => g.IdLoteProducto == lote).ToList();
            return new()
            {
                Nombre = nombre, IdLoteProducto = lote, Condicion = condicion, GarantiaDias = dias ?? diasFactura,
                ConGarantia = suyas.Count > 0, IdGarantiaLibre = suyas.FirstOrDefault(g => g.Libre)?.IdGarantiaCliente,
                IdFacturaDetalle = orden.Facturado?.IdFacturaDetalle, IdOrden = idOrden
            };
        }
        var conceptos = repuestos.Select(r => Concepto($"{r.Nombre} ({r.Serial})", r.IdLoteProducto, r.Condicion, r.GarantiaDias)).ToList();
        if (orden.ConTrabajo) conceptos.Insert(0, Concepto("Servicio general", null, null, orden.GarantiaDias));
        return new()
        {
            IdOrden = idOrden, Codigo = orden.Codigo, IdCliente = orden.IdCliente, Cliente = orden.Cliente, Equipo = orden.Equipo,
            Entregada = orden.Entregada, Cancelada = orden.Cancelada, FechaEntrega = orden.FechaEntrega,
            IdSolicitudAbierta = orden.Abierta, Conceptos = conceptos
        };
    }

    internal static async Task<IReadOnlyList<OrdenOrigenDto>> OrdenesAsync(
        ApplicationDbContext context, string texto, CancellationToken cancellationToken)
        => await context.OrdenesServicio.AsNoTracking()
            .Where(o => o.Equipo != null && (o.FechaEntrega != null || o.IdEstadoServicio == EstadosServicioSistema.Entregado)
                && (o.Codigo.Contains(texto) || o.Equipo.Serial == texto || o.Equipo.Cliente.NumDoc == texto || o.Equipo.Cliente.Nombre.Contains(texto)))
            .OrderByDescending(o => o.IdOrdenServicio).Take(Maximo)
            .Select(o => new OrdenOrigenDto(o.IdOrdenServicio, o.Codigo, o.Equipo!.Cliente.Nombre,
                o.Equipo.Marca.Nombre + " " + o.Equipo.Modelo + " / " + o.Equipo.Serial, o.FechaEntrega)).ToListAsync(cancellationToken);

    // El saldo también sirve para ubicar la venta.
    internal static async Task<IReadOnlyList<FacturaOrigenDto>> FacturasAsync(
        ApplicationDbContext context, string texto, CancellationToken cancellationToken)
        => await context.Facturas.AsNoTracking().Where(f => f.Estado != EstadoFacturaEnum.ANULADA
                && (f.NumeroFactura.Contains(texto) || f.NumeroFacturaFactus == texto || f.CufeFactus == texto || f.Cliente.NumDoc == texto || f.Cliente.Nombre.Contains(texto)
                    || f.Detalles.Any(d => d.LoteProducto!.Serial == texto || d.LoteProducto.SerialFabricante == texto)))
            .OrderByDescending(f => f.IdFactura).Take(Maximo)
            .Select(f => new FacturaOrigenDto(f.IdFactura, f.NumeroFactura, f.Cliente.Nombre, f.FechaFactura, f.SaldoPendiente))
            .ToListAsync(cancellationToken);

    internal static async Task<IReadOnlyList<ClienteOrigenDto>> ClientesAsync(
        ApplicationDbContext context, string texto, CancellationToken cancellationToken)
        => await context.Clientes.AsNoTracking().Where(c => c.NumDoc == texto || c.Nombre.Contains(texto))
            .OrderBy(c => c.Nombre).ThenBy(c => c.IdCliente).Take(Maximo)
            .Select(c => new ClienteOrigenDto(c.IdCliente, c.Nombre, c.NumDoc)).ToListAsync(cancellationToken);

    internal static Task<ClienteReclamanteDto?> ReclamanteAsync(
        ApplicationDbContext context, int idCliente, CancellationToken cancellationToken)
        => context.Clientes.AsNoTracking().Where(c => c.IdCliente == idCliente)
            .Select(c => new ClienteReclamanteDto(c.IdCliente, c.Nombre, c.Equipos.Where(e => e.Activo).OrderBy(e => e.IdEquipo)
                .Select(e => new EquipoReclamanteDto(e.IdEquipo, e.Marca.Nombre + " " + e.Modelo + " / " + e.Serial)).ToList()))
            .SingleOrDefaultAsync(cancellationToken);

    internal static async Task<IReadOnlyList<DeudaGarantiaDto>> DeudaAsync(
        ApplicationDbContext context, int? idFactura, int? idOrden, CancellationToken cancellationToken)
    {
        var facturas = await context.Facturas.AsNoTracking().Where(f => f.Estado != EstadoFacturaEnum.ANULADA && (f.IdFactura == idFactura
                || (idOrden != null && (f.IdOrdenServicio == idOrden || f.Detalles.Any(d => d.OrdenServicioDetalle!.IdOrdenServicio == idOrden)))))
            .OrderBy(f => f.IdFactura)
            .Select(f => new DeudaGarantiaDto(f.IdFactura, f.NumeroFactura, f.SaldoPendiente,
                f.OrdenServicio!.FechaVencimientoCredito ?? f.FechaVencimiento)).ToListAsync(cancellationToken);
        if (facturas.Count > 0 || idOrden is null) return facturas;
        // Sin factura, la deuda es lo que falta por pagar de la orden.
        return await context.OrdenesServicio.AsNoTracking()
            .Where(o => o.IdOrdenServicio == idOrden && o.CostoTotal > 0 && o.IdGarantiaCliente == null
                && o.IdEstadoServicio != EstadosServicioSistema.Cancelado
                && !context.SolicitudesGarantia.Any(s => s.IdOrdenServicio == idOrden && s.Decision == CoberturaGarantiaEnum.APROBADA))
            .Select(o => new DeudaGarantiaDto(null, o.Codigo,
                o.CostoTotal - (o.PagosCartera.Where(p => p.IdFactura == null).Sum(p => (decimal?)p.Abono) ?? 0),
                o.FechaVencimientoCredito)).ToListAsync(cancellationToken);
    }
}
