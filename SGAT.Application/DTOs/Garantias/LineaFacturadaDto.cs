using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

// Una línea de factura vista desde Garantías: qué se sabe de ella y si se puede reclamar sin garantía registrada.
public sealed record LineaFacturadaDto
{
    public int IdFacturaDetalle { get; init; }
    public int IdFactura { get; init; }
    public string NumeroFactura { get; init; } = string.Empty;
    public bool Anulada { get; init; }
    public int IdCliente { get; init; }
    public string Cliente { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public int Cantidad { get; init; }
    public int GarantiaDias { get; init; }
    public CondicionProductoEnum? Condicion { get; init; }
    public int? IdLoteProducto { get; init; }
    public string? Serial { get; init; }
    public bool UnidadSinEntregar { get; init; }
    public DateTime? FechaVenta { get; init; }
    public int? IdOrden { get; init; }
    public string? CodigoOrden { get; init; }
    public string? Equipo { get; init; }
    public bool OrdenEntregada { get; init; }
    public DateTime? FechaEntregaOrden { get; init; }
    public int Garantias { get; init; }
    public int UltimaUnidad { get; init; }
    // Una garantía de la línea que nadie está reclamando.
    public int? IdGarantiaLibre { get; init; }
    public int? IdSolicitudAbierta { get; init; }

    // Un producto puede haberse entregado antes que el equipo de su orden.
    public DateTime? FechaEntrega => FechaVenta ?? FechaEntregaOrden;

    // La de un servicio con orden es la general de esa orden.
    public bool EsServicioDeOrden => Tipo == "SERVICIO" && IdOrden.HasValue;

    // Cada unidad de un producto tiene su garantía. Un servicio tiene una sola.
    public bool ConGarantia => Garantias >= (Tipo == "PRODUCTO" ? Cantidad : 1);

    public string? Impedimento => Anulada ? "La factura está anulada."
        : IdSolicitudAbierta.HasValue ? "Ya tiene una solicitud abierta."
        : ConGarantia ? "Ya tiene su garantía registrada. Recíbela desde ahí."
        : UnidadSinEntregar || (IdOrden.HasValue && !OrdenEntregada) ? "Todavía no se ha entregado."
        : null;
}
