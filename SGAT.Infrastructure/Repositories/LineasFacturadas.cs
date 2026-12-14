using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Domain.Constants;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

// Lo que Garantías necesita saber de una factura. GarantiasRepository lo expone.
internal static class LineasFacturadas
{
    internal static async Task<IReadOnlyList<LineaFacturadaDto>> ConsultarAsync(
        ApplicationDbContext context, int idFactura, CancellationToken cancellationToken)
    {
        var lineas = await (from d in context.FacturaDetalles.AsNoTracking()
                  where d.IdFactura == idFactura
                  orderby d.IdFacturaDetalle
                  let idOrden = d.OrdenServicioDetalle != null ? d.OrdenServicioDetalle.IdOrdenServicio : d.Factura.IdOrdenServicio
                  let orden = context.OrdenesServicio.FirstOrDefault(o => o.IdOrdenServicio == idOrden)
                  let venta = context.MovimientosInventario
                      .Where(m => m.IdFacturaDetalle == d.IdFacturaDetalle && m.Tipo == TipoMovimientoEnum.VENTA)
                      .Min(m => (DateTime?)m.CreatedAt)
                  let deServicio = d.Tipo == "SERVICIO"
                  select new LineaFacturadaDto
                  {
                      IdFacturaDetalle = d.IdFacturaDetalle, IdFactura = d.IdFactura, NumeroFactura = d.Factura.NumeroFactura,
                      Anulada = d.Factura.Estado == EstadoFacturaEnum.ANULADA, IdCliente = d.Factura.IdCliente,
                      Cliente = d.Factura.Cliente.Nombre, Tipo = d.Tipo, Descripcion = d.Descripcion, Cantidad = d.Cantidad,
                      GarantiaDias = d.GarantiaDias ?? (deServicio && orden != null ? orden.GarantiaDias : null) ?? d.Factura.GarantiaDias,
                      Condicion = deServicio ? null : d.LoteProducto != null ? d.LoteProducto!.Producto.Condicion
                          : d.Producto != null ? d.Producto!.Condicion : (CondicionProductoEnum?)null,
                      IdLoteProducto = d.IdLoteProducto,
                      Serial = d.LoteProducto == null ? null : d.LoteProducto.Serial,
                      UnidadSinEntregar = d.LoteProducto != null && venta == null && d.LoteProducto.Estado != EstadoLoteProductoEnum.VENDIDO,
                      FechaVenta = venta,
                      IdOrden = idOrden, CodigoOrden = orden == null ? null : orden.Codigo,
                      Equipo = orden == null || orden.Equipo == null ? null
                          : orden.Equipo.Marca.Nombre + " " + orden.Equipo.Modelo + " / " + orden.Equipo.Serial,
                      OrdenEntregada = orden != null && (orden.FechaEntrega != null || orden.IdEstadoServicio == EstadosServicioSistema.Entregado),
                      FechaEntregaOrden = orden == null ? null : orden.FechaEntrega,
                      IdSolicitudAbierta = context.SolicitudesGarantia.Where(s => (s.IdFacturaDetalle == d.IdFacturaDetalle
                              || (deServicio && idOrden != null && s.IdOrdenServicioOrigen == idOrden))
                              && s.IdGarantiaCliente == null && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA)
                          .Select(s => (int?)s.IdSolicitudGarantia).FirstOrDefault()
                  }).ToListAsync(cancellationToken);
        var ids = lineas.Select(l => (int?)l.IdFacturaDetalle).ToList();
        var ordenes = lineas.Where(l => l.EsServicioDeOrden).Select(l => l.IdOrden).Distinct().ToList();
        // Sin las renovaciones.
        var garantias = await context.GarantiasCliente.AsNoTracking()
            .Where(g => g.Estado != EstadoGarantiaEnum.ANULADA && g.IdGarantiaClienteAnterior == null
                && (ids.Contains(g.IdFacturaDetalle) || ordenes.Contains(g.IdOrdenServicioOrigen)))
            .OrderBy(g => g.IdGarantiaCliente)
            .Select(g => new GarantiaDeLinea(g.IdGarantiaCliente, g.IdFacturaDetalle, g.IdOrdenServicioOrigen, g.IdLoteProducto, g.NumeroUnidad,
                g.Estado != EstadoGarantiaEnum.SUSTITUIDA && !context.SolicitudesGarantia.Any(s => s.IdGarantiaCliente == g.IdGarantiaCliente
                    && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA))).ToListAsync(cancellationToken);
        return lineas.Select(l =>
        {
            var suyas = garantias.Where(g => g.Cubre(l)).ToList();
            return l with
            {
                Garantias = suyas.Count, UltimaUnidad = suyas.Max(g => g.NumeroUnidad) ?? 0,
                IdGarantiaLibre = suyas.FirstOrDefault(g => g.Libre)?.Id
            };
        }).ToList();
    }

    private sealed record GarantiaDeLinea(int Id, int? IdLinea, int? IdOrden, int? IdLoteProducto, int? NumeroUnidad, bool Libre)
    {
        // La general de una orden cubre cualquiera de sus líneas de servicio y ninguna de producto.
        // Los repuestos de la orden cuelgan de la línea del servicio, pero no son de ella.
        public bool Cubre(LineaFacturadaDto linea) => IdOrden.HasValue && IdLoteProducto is null && NumeroUnidad is null
            ? linea.Tipo == "SERVICIO" && (IdLinea == linea.IdFacturaDetalle || IdOrden == linea.IdOrden)
            : IdLinea == linea.IdFacturaDetalle && (IdLoteProducto is null || IdLoteProducto == linea.IdLoteProducto);
    }
}
