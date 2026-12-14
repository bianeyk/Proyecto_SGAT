using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.Tecnico;

// Precio es el de venta al reservar. El costo de compra nunca llega al Taller.
public sealed record RepuestoOrdenDto(
    int Id, string Producto, string Serial, string? SerialFabricante, decimal Precio, EstadoOrdenServicioProductoEnum Estado,
    CondicionProductoEnum Condicion, int? GarantiaDias);

public sealed record RepuestoDisponibleDto(int IdProducto, string Nombre, string? Codigo, int Disponibles, decimal Precio);

// Sin unidad elegida, SGAT toma la más antigua.
public sealed record ReservarRepuestoDto(int OrdenId, string Version, Guid Operacion, int IdProducto, int? IdUnidad);

public sealed record CambiarRepuestoDto(int OrdenId, string Version, int IdRepuesto, AccionRepuesto Accion, string? Motivo);

public sealed record PlazoRepuestoDto(int IdRepuesto, int Dias);

public enum AccionRepuesto
{
    Instalar,
    Retirar,
    Liberar,
    ReportarDefecto
}
