using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Garantias;

// Algo que se le entregó al cliente y podría tener garantía: el servicio general de una orden, un repuesto o una línea facturada.
public sealed record ConceptoReconocibleDto
{
    public required string Nombre { get; init; }
    public int? IdLoteProducto { get; init; }
    public CondicionProductoEnum? Condicion { get; init; }
    public int? GarantiaDias { get; init; } // null: SGAT no sabe qué plazo se ofreció
    public bool ConGarantia { get; init; }
    public int? IdGarantiaLibre { get; init; } // registrada y sin reclamación abierta
    public int? IdFacturaDetalle { get; init; }
    public int? IdOrden { get; init; }
    public int? NumeroUnidad { get; init; }
}

// Lo que falta para dar garantía a una solicitud que se recibió sin ella.
public sealed record ReconocimientoDto(
    string Origen, DateTime? FechaEntrega, IReadOnlyList<ConceptoReconocibleDto> Conceptos, bool ConSoporteExterno = false)
{
    // Si SGAT no tiene la entrega, o solo hay un documento externo, responde el Administrador.
    public bool SoloAdministrador => ConSoporteExterno || FechaEntrega is null;
}

// Una orden entregada vista desde Garantías, tenga factura o no.
public sealed record OrdenReclamableDto
{
    public int IdOrden { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public int IdCliente { get; init; }
    public string Cliente { get; init; } = string.Empty;
    public string? Equipo { get; init; }
    public bool Entregada { get; init; }
    public bool Cancelada { get; init; }
    public DateTime? FechaEntrega { get; init; }
    public int? IdSolicitudAbierta { get; init; }
    public IReadOnlyList<ConceptoReconocibleDto> Conceptos { get; init; } = [];

    public string? Impedimento => Cancelada ? "La orden se canceló: no hay un trabajo que cubrir."
        : !Entregada ? "Todavía no se ha entregado."
        : IdSolicitudAbierta.HasValue ? "Ya tiene una solicitud abierta."
        : Conceptos.Count == 0 ? "No tiene un trabajo propio ni repuestos que cubrir."
        : Conceptos.All(c => c.ConGarantia) ? "Ya tiene sus garantías registradas. Recíbela desde ahí."
        : null;
}

public sealed record FacturaOrigenDto(int IdFactura, string Numero, string Cliente, DateTime Fecha, decimal Saldo);
public sealed record OrdenOrigenDto(int IdOrden, string Codigo, string Cliente, string? Equipo, DateTime? FechaEntrega);
public sealed record ClienteOrigenDto(int IdCliente, string Nombre, string Documento);

// Dónde puede estar lo que el cliente reclama. Cada lista trae solo las primeras coincidencias.
public sealed record OrigenReclamacionDto(
    IReadOnlyList<GarantiaClienteResumenDto> Garantias, IReadOnlyList<OrdenOrigenDto> Ordenes,
    IReadOnlyList<FacturaOrigenDto> Facturas, IReadOnlyList<ClienteOrigenDto> Clientes);

public sealed record ClienteReclamanteDto(int IdCliente, string Nombre, IReadOnlyList<EquipoReclamanteDto> Equipos);
public sealed record EquipoReclamanteDto(int IdEquipo, string Nombre);

// Solo informa: deber una factura no quita, aplaza ni rechaza la garantía.
// IdFactura null: la orden todavía no tiene factura y Numero es su código.
public sealed record DeudaGarantiaDto(int? IdFactura, string Numero, decimal Saldo, DateTime? FechaVencimiento)
{
    public int DiasMora { get; init; }
}
