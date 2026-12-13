namespace SGAT.Application.DTOs.Inventario;

// Operaciones sobre unidades que ya existen. Los ingresos tienen su propio método.
public enum OperacionInventario
{
    Reservar,
    LiberarReserva,
    ConsumirEnOrden,
    BloquearDefecto,
    EntregarVenta,
    BloquearDisponible,
    IniciarRevision,
    Recuperar,
    DarDeBaja,
    AjustarSalida,
    Reincorporar,
    // Garantías: una unidad propia defectuosa o la de un cliente va al proveedor y vuelve.
    EnviarAlProveedor,
    RecibirDelProveedor,
    DejarAlProveedor,
    DescartarDeGarantia,
    DevolverVendida,
    DevolverUsada,
    EntregarReemplazo
}

// Operacion identifica una sola llamada: repetirla con los mismos datos no vuelve a mover nada.
// Usuario es el id del usuario, no su nombre.
// Un AJUSTE_SALIDA con proveedor es la anulación de la compra de esa unidad. Sin proveedor, es una corrección suelta.
public sealed record ContextoInventarioDto(
    Guid Operacion, string Usuario, string Motivo, int? IdOrdenServicio = null, int? IdProveedor = null);

// En una venta cada unidad tiene su propia línea de factura. En un envío al proveedor, su propio reclamo.
public sealed record UnidadInventarioDto(int IdLoteProducto, int? IdFacturaDetalle = null, int? IdGarantiaProveedor = null);

// Una línea de una compra ya guardada. Los seriales de fábrica son opcionales y van en el orden de las unidades.
public sealed record UnidadesCompradasDto(
    int IdCompraDetalle, int GarantiaProveedorDias, DateTime FechaIngreso, IReadOnlyList<string?>? SerialesFabricante = null);

// Unidades propias que no vienen de un proveedor. Entran en revisión, sin sumar existencias.
public sealed record UnidadesPropiasDto(
    int IdProducto, int Cantidad, decimal CostoUnitario, IReadOnlyList<string?> SerialesFabricante);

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
