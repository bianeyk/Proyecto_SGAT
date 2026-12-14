using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

// Un solo criterio de "factura de la orden": por la factura o por una línea ligada a un servicio de la orden.
internal static class FacturasDeOrdenConsulta
{
    public static IQueryable<Factura> DeOrden(this IQueryable<Factura> facturas, int idOrden) =>
        facturas.Where(f => f.IdOrdenServicio == idOrden || f.Detalles.Any(d =>
            d.OrdenServicioDetalle != null && d.OrdenServicioDetalle.IdOrdenServicio == idOrden));

    public static IQueryable<Factura> Vigentes(this IQueryable<Factura> facturas) =>
        facturas.Where(f => f.Estado != EstadoFacturaEnum.ANULADA);
}
