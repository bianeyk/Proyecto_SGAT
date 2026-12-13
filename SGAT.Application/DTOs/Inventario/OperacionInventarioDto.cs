namespace SGAT.Application.DTOs.Inventario;

// Operaciones sobre unidades que ya existen. El ingreso por compra tiene su propio método.
public enum OperacionInventario
{
    Reservar,
    LiberarReserva,
    ConsumirEnOrden,
    BloquearDefecto,
    EntregarVenta
}

// Operacion identifica una sola llamada: repetirla con los mismos datos no vuelve a mover nada.
// Usuario es el id del usuario, no su nombre.
public sealed record ContextoInventarioDto(Guid Operacion, string Usuario, string Motivo, int? IdOrdenServicio = null);

// En una venta cada unidad tiene su propia línea de factura.
public sealed record UnidadInventarioDto(int IdLoteProducto, int? IdFacturaDetalle = null);

// Una línea de una compra ya guardada. Los seriales de fábrica son opcionales y van en el orden de las unidades.
public sealed record UnidadesCompradasDto(
    int IdCompraDetalle, int GarantiaProveedorDias, DateTime FechaIngreso, IReadOnlyList<string?>? SerialesFabricante = null);

// La línea como está en la base. De aquí salen producto, cantidad y costo.
public sealed record DetalleCompraDto(
    int IdCompraDetalle, int IdProducto, int IdProveedor, int Cantidad, decimal CostoUnitario, bool Recibida);

// Para quién quedó apartada una unidad.
public sealed record ReservaUnidadDto(int IdLoteProducto, int? IdOrdenServicio, int? IdFacturaDetalle);

public sealed record UnidadDisponibleDto(int IdLoteProducto, string Serial, string? SerialFabricante);

// Una entrada por unidad vendida, en el orden de las líneas. Null deja que SGAT tome la más antigua.
public sealed record ReservaVentaDto(Guid Operacion, string Usuario, IReadOnlyList<int?> Elegidas);

// Lo que dicen las unidades reales de un producto, para compararlo con sus saldos.
public sealed record SaldoUnidadesDto(int Actual, int Reservado);
