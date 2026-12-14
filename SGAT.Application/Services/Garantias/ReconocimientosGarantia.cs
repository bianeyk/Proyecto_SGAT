using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Repositories;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Qué se puede reconocer en una solicitud recibida sin garantía. La pantalla y el guardado usan la misma respuesta.
internal static class ReconocimientosGarantia
{
    public static async Task<ReconocimientoDto?> DeAsync(
        IGarantiasRepository consultas, SolicitudGarantiaDetalleDto solicitud, CancellationToken cancellationToken)
    {
        if (solicitud.Resumen is not { IdGarantiaCliente: null, Decision: CoberturaGarantiaEnum.PENDIENTE }) return null;
        if (solicitud is { IdFactura: int factura, IdFacturaDetalle: int detalle })
            return (await consultas.ConsultarLineasFacturaAsync(factura, cancellationToken))
                .Where(l => l.IdFacturaDetalle == detalle).Select(DeLinea).SingleOrDefault();
        if (solicitud.IdOrdenOrigen is int orden)
            return await consultas.ConsultarOrdenReclamableAsync(orden, cancellationToken) is { } o
                ? new($"Orden {o.Codigo}", o.FechaEntrega, Disponibles(o.Conceptos)) : null;
        return new($"{solicitud.TipoSoporte?.Texto()} {solicitud.ReferenciaSoporte}", null,
            [new() { Nombre = solicitud.Resumen.Concepto }], ConSoporteExterno: true);
    }

    private static ReconocimientoDto DeLinea(LineaFacturadaDto linea) => new($"Factura {linea.NumeroFactura}", linea.FechaEntrega, Disponibles(
    [
        new()
        {
            Nombre = linea.Descripcion, IdLoteProducto = linea.IdLoteProducto, Condicion = linea.Condicion,
            GarantiaDias = linea.GarantiaDias > 0 ? linea.GarantiaDias : null,
            ConGarantia = linea.ConGarantia, IdGarantiaLibre = linea.IdGarantiaLibre,
            IdFacturaDetalle = linea.IdFacturaDetalle, IdOrden = linea.IdOrden,
            NumeroUnidad = linea.IdLoteProducto is null && !linea.EsServicioDeOrden ? linea.UltimaUnidad + 1 : null
        }
    ]));

    // Las que ya tienen su propia reclamación no sirven para esta.
    private static List<ConceptoReconocibleDto> Disponibles(IEnumerable<ConceptoReconocibleDto> conceptos) =>
        conceptos.Where(c => !c.ConGarantia || c.IdGarantiaLibre.HasValue).ToList();
}
