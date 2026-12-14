using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Una garantía por cada servicio facturado y una por cada repuesto entregado, con su unidad.
// Los productos de la factura no van aquí: los cubre VentaUnidades cuando se entregan.
public sealed class CoberturasOrden(IFacturaRepository facturas, IRepuestosOrdenRepository repuestos) : ICoberturasOrden
{
    private const string Servicio = "SERVICIO";

    public async Task IniciarAsync(int idOrden, DateTime fechaEntrega, CancellationToken cancellationToken)
    {
        var vigentes = await facturas.VigentesDeOrdenAsync(idOrden, cancellationToken);
        if (vigentes.Count == 0) return;
        if (vigentes.FirstOrDefault(f => f.GarantiaDias <= 0) is { } sinDias)
            throw new InvalidOperationException(
                $"La factura {sinDias.NumeroFactura} no tiene días de garantía. Defínelos en la factura antes de entregar.");
        // Anular y volver a facturar no puede alargar ni acortar lo que el cliente ya recibió.
        if (await facturas.DiasGarantiaAnuladaAsync(idOrden, cancellationToken) is int dias && vigentes.Any(f => f.GarantiaDias != dias))
            throw new InvalidOperationException($"La orden ya se entregó con {dias} días de garantía. La factura nueva debe conservarlos.");
        foreach (var factura in vigentes)
            foreach (var detalle in factura.Detalles.Where(d => d.Tipo == Servicio && d.GarantiasCliente.All(g => g.NumeroUnidad is null)))
                Agregar(factura, detalle, idOrden, fechaEntrega, numeroUnidad: 1);
        await CubrirRepuestosAsync(vigentes, idOrden, fechaEntrega, cancellationToken);
    }

    // El repuesto no tiene línea propia en la factura: se cobra dentro del servicio y se cuelga de él.
    private async Task CubrirRepuestosAsync(
        IReadOnlyList<Factura> vigentes, int idOrden, DateTime fechaEntrega, CancellationToken cancellationToken)
    {
        var entregados = await repuestos.EnEstadoAsync(idOrden, EstadoOrdenServicioProductoEnum.ENTREGADO, cancellationToken);
        if (entregados.Count == 0) return;
        var cubiertas = vigentes.SelectMany(f => f.Detalles).SelectMany(d => d.GarantiasCliente)
            .Select(g => g.IdLoteProducto).ToHashSet();
        var linea = vigentes[0].Detalles.OrderByDescending(d => d.Tipo == Servicio).ThenBy(d => d.IdFacturaDetalle).First();
        foreach (var repuesto in entregados)
            if (cubiertas.Add(repuesto.IdLoteProducto))
                Agregar(vigentes[0], linea, idOrden, fechaEntrega, idLoteProducto: repuesto.IdLoteProducto);
    }

    private static void Agregar(Factura factura, FacturaDetalle detalle, int idOrden, DateTime fechaEntrega,
        int? numeroUnidad = null, int? idLoteProducto = null) =>
        detalle.GarantiasCliente.Add(new GarantiaCliente
        {
            IdFacturaDetalle = detalle.IdFacturaDetalle, IdOrdenServicioOrigen = idOrden, NumeroUnidad = numeroUnidad,
            IdLoteProducto = idLoteProducto, FechaInicio = fechaEntrega, GarantiaDias = factura.GarantiaDias,
            Estado = EstadoGarantiaEnum.ACTIVA
        });
}
