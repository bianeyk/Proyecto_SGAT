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
        => await (from d in context.FacturaDetalles.AsNoTracking()
                  where d.IdFactura == idFactura
                  let idOrden = d.OrdenServicioDetalle != null ? d.OrdenServicioDetalle.IdOrdenServicio : d.Factura.IdOrdenServicio
                  let orden = context.OrdenesServicio.FirstOrDefault(o => o.IdOrdenServicio == idOrden)
                  let venta = context.MovimientosInventario
                      .Where(m => m.IdFacturaDetalle == d.IdFacturaDetalle && m.Tipo == TipoMovimientoEnum.VENTA)
                      .Min(m => (DateTime?)m.CreatedAt)
                  // Sin los repuestos de la orden, que cuelgan de la línea del servicio, ni las renovaciones.
                  let propias = d.GarantiasCliente.Where(g => g.Estado != EstadoGarantiaEnum.ANULADA
                      && g.IdGarantiaClienteAnterior == null && (g.IdLoteProducto == null || g.IdLoteProducto == d.IdLoteProducto))
                  orderby d.IdFacturaDetalle
                  select new LineaFacturadaDto
                  {
                      IdFacturaDetalle = d.IdFacturaDetalle, IdFactura = d.IdFactura, NumeroFactura = d.Factura.NumeroFactura,
                      Anulada = d.Factura.Estado == EstadoFacturaEnum.ANULADA, IdCliente = d.Factura.IdCliente,
                      Cliente = d.Factura.Cliente.Nombre, Tipo = d.Tipo, Descripcion = d.Descripcion, Cantidad = d.Cantidad,
                      GarantiaDias = d.Factura.GarantiaDias, IdLoteProducto = d.IdLoteProducto,
                      Serial = d.LoteProducto == null ? null : d.LoteProducto.Serial,
                      UnidadSinEntregar = d.LoteProducto != null && venta == null && d.LoteProducto.Estado != EstadoLoteProductoEnum.VENDIDO,
                      FechaVenta = venta,
                      IdOrden = idOrden, CodigoOrden = orden == null ? null : orden.Codigo,
                      Equipo = orden == null || orden.Equipo == null ? null
                          : orden.Equipo.Marca.Nombre + " " + orden.Equipo.Modelo + " / " + orden.Equipo.Serial,
                      OrdenEntregada = orden != null && (orden.FechaEntrega != null || orden.IdEstadoServicio == EstadosServicioSistema.Entregado),
                      FechaEntregaOrden = orden == null ? null : orden.FechaEntrega,
                      Garantias = propias.Count(), UltimaUnidad = propias.Max(g => g.NumeroUnidad) ?? 0,
                      IdGarantiaLibre = propias.Where(g => g.Estado != EstadoGarantiaEnum.SUSTITUIDA
                              && !context.SolicitudesGarantia.Any(s => s.IdGarantiaCliente == g.IdGarantiaCliente
                                  && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA))
                          .OrderBy(g => g.IdGarantiaCliente).Select(g => (int?)g.IdGarantiaCliente).FirstOrDefault(),
                      IdSolicitudAbierta = context.SolicitudesGarantia.Where(s => s.IdFacturaDetalle == d.IdFacturaDetalle
                              && s.IdGarantiaCliente == null && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA)
                          .Select(s => (int?)s.IdSolicitudGarantia).FirstOrDefault()
                  }).ToListAsync(cancellationToken);
}
