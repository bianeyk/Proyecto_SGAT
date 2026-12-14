using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Al entregar una orden nacen una garantía general del servicio y una por cada repuesto, con factura o sin ella.
// Los productos de la factura no van aquí: los cubre VentaUnidades cuando se entregan.
public sealed class CoberturasOrden(
    ICoberturasOrdenRepository ordenes, IFacturaRepository facturas, IRepuestosOrdenRepository repuestos,
    IPoliticaGarantia politica) : ICoberturasOrden
{
    private const string Servicio = "SERVICIO";

    public async Task IniciarAsync(OrdenServicio orden, bool cubiertaPorGarantia, CancellationToken cancellationToken)
    {
        var vigentes = await facturas.VigentesDeOrdenAsync(orden.IdOrdenServicio, cancellationToken);
        var linea = Linea(vigentes)?.IdFacturaDetalle;
        // Reparar por garantía no da al servicio un plazo nuevo (RF-GCL-16). Sus repuestos sí tienen el suyo.
        if (cubiertaPorGarantia || orden.EstadoOrden == EstadoOrden.NoReparable) orden.GarantiaDias = null;
        else if (orden.EstadoOrden == EstadoOrden.Finalizado) orden.GarantiaDias = politica.Predeterminado(null, orden.GarantiaDias ?? PlazoServicio(vigentes));
        if (orden.GarantiaDias is int dias) Agregar(orden, dias, linea);

        var entregados = await EntregadosAsync(orden.IdOrdenServicio, cancellationToken);
        var plazos = (await repuestos.PlazosAsync(entregados.Select(r => r.IdProducto).Distinct().ToList(), cancellationToken))
            .ToDictionary(p => p.IdProducto);
        foreach (var repuesto in entregados)
        {
            var plazo = plazos[repuesto.IdProducto];
            // Los reservados antes de guardar el plazo lo toman ahora. Ninguno queda bajo el mínimo de su condición.
            repuesto.GarantiaDias = politica.Predeterminado(plazo.Condicion, repuesto.GarantiaDias ?? plazo.GarantiaDias);
            Agregar(orden, repuesto.GarantiaDias.Value, linea, repuesto.IdLoteProducto, plazo.Condicion);
        }
    }

    public async Task VincularFacturaAsync(int idOrden, CancellationToken cancellationToken)
    {
        var orden = await ordenes.ObtenerAsync(idOrden, cancellationToken);
        var vigentes = await facturas.VigentesDeOrdenAsync(idOrden, cancellationToken);
        if (orden?.FechaEntrega is null || Linea(vigentes) is not { } linea) return;
        var garantias = await ordenes.OriginalesAsync(idOrden, cancellationToken);
        if (garantias.Count == 0)
        {
            await RestablecerAsync(orden, linea.IdFacturaDetalle, cancellationToken);
            return;
        }
        // Solo cambia la referencia: ni el inicio ni los días dependen de la factura.
        var numero = 0;
        foreach (var garantia in garantias.Where(g => vigentes.All(f => f.Detalles.All(d => d.IdFacturaDetalle != g.IdFacturaDetalle))))
        {
            garantia.IdFacturaDetalle = linea.IdFacturaDetalle;
            if (garantia.NumeroUnidad.HasValue) garantia.NumeroUnidad = ++numero;
        }
    }

    // Antes, anular la factura anulaba también las garantías. La nueva las devuelve con los mismos días y la misma fecha.
    private async Task RestablecerAsync(OrdenServicio orden, int idLinea, CancellationToken cancellationToken)
    {
        if (await facturas.DiasGarantiaAnuladaAsync(orden.IdOrdenServicio, cancellationToken) is not int dias) return;
        Agregar(orden, dias, idLinea);
        foreach (var repuesto in await EntregadosAsync(orden.IdOrdenServicio, cancellationToken))
            Agregar(orden, dias, idLinea, repuesto.IdLoteProducto);
    }

    private Task<IReadOnlyList<OrdenServicioDetalleProducto>> EntregadosAsync(int idOrden, CancellationToken cancellationToken) =>
        repuestos.EnEstadoAsync(idOrden, EstadoOrdenServicioProductoEnum.ENTREGADO, cancellationToken);

    // Una orden terminada antes de guardar su plazo conserva el de su factura, si es mayor.
    private int PlazoServicio(IReadOnlyList<Factura> vigentes) =>
        Math.Max(politica.Predeterminado(null, null), vigentes.Select(f => f.GarantiaDias).DefaultIfEmpty().Max());

    private static FacturaDetalle? Linea(IReadOnlyList<Factura> vigentes) =>
        vigentes.SelectMany(f => f.Detalles).OrderByDescending(d => d.Tipo == Servicio).ThenBy(d => d.IdFacturaDetalle).FirstOrDefault();

    private void Agregar(OrdenServicio orden, int dias, int? idLinea,
        int? idLoteProducto = null, CondicionProductoEnum? condicion = null) =>
        ordenes.Agregar(new GarantiaCliente
        {
            IdFacturaDetalle = idLinea, IdOrdenServicioOrigen = orden.IdOrdenServicio, IdLoteProducto = idLoteProducto,
            Condicion = condicion, FechaInicio = orden.FechaEntrega!.Value, GarantiaDias = dias, Estado = EstadoGarantiaEnum.ACTIVA
        });
}
