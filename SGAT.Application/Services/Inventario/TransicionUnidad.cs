using SGAT.Application.DTOs.Inventario;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

// Qué exige y qué deja cada operación. Los deltas son sobre los saldos del producto, por unidad.
// Sin movimiento, la operación no cambia cantidades y la registra quien la pide.
internal sealed record TransicionUnidad(
    IReadOnlyList<EstadoLoteProductoEnum> Desde, EstadoLoteProductoEnum Hasta, TipoMovimientoEnum? Movimiento,
    int Actual, int Reservado)
{
    // La unidad de un cliente va y vuelve del proveedor sin entrar al inventario propio (RF-GPR-09).
    public bool AdmiteDelCliente { get; init; }
    public CustodiaLoteProductoEnum? Queda { get; init; }

    private static readonly IReadOnlyDictionary<OperacionInventario, TransicionUnidad> Tabla =
        new Dictionary<OperacionInventario, TransicionUnidad>
        {
            [OperacionInventario.Reservar] = new([EstadoLoteProductoEnum.DISPONIBLE],
                EstadoLoteProductoEnum.RESERVADO, TipoMovimientoEnum.RESERVA, 0, 1),
            [OperacionInventario.LiberarReserva] = new([EstadoLoteProductoEnum.RESERVADO],
                EstadoLoteProductoEnum.DISPONIBLE, TipoMovimientoEnum.LIBERACION_RESERVA, 0, -1),
            [OperacionInventario.ConsumirEnOrden] = new([EstadoLoteProductoEnum.RESERVADO],
                EstadoLoteProductoEnum.CONSUMIDO, TipoMovimientoEnum.CONSUMO_SERVICIO, -1, -1),
            [OperacionInventario.BloquearDefecto] = new([EstadoLoteProductoEnum.RESERVADO],
                EstadoLoteProductoEnum.DEFECTUOSO, TipoMovimientoEnum.BLOQUEO_DEFECTO, -1, -1),
            [OperacionInventario.EntregarVenta] = new([EstadoLoteProductoEnum.RESERVADO],
                EstadoLoteProductoEnum.VENDIDO, TipoMovimientoEnum.VENTA, -1, -1),
            [OperacionInventario.BloquearDisponible] = new([EstadoLoteProductoEnum.DISPONIBLE],
                EstadoLoteProductoEnum.DEFECTUOSO, TipoMovimientoEnum.BLOQUEO_DEFECTO, -1, 0),
            [OperacionInventario.IniciarRevision] = new([EstadoLoteProductoEnum.DEFECTUOSO],
                EstadoLoteProductoEnum.EN_REVISION, null, 0, 0),
            [OperacionInventario.Recuperar] = new([EstadoLoteProductoEnum.EN_REVISION],
                EstadoLoteProductoEnum.DISPONIBLE, TipoMovimientoEnum.RECUPERACION_PRODUCTO, 1, 0),
            [OperacionInventario.DarDeBaja] = new([EstadoLoteProductoEnum.DEFECTUOSO, EstadoLoteProductoEnum.EN_REVISION],
                EstadoLoteProductoEnum.BAJA, TipoMovimientoEnum.BAJA_PRODUCTO, 0, 0),
            [OperacionInventario.AjustarSalida] = new([EstadoLoteProductoEnum.DISPONIBLE],
                EstadoLoteProductoEnum.BAJA, TipoMovimientoEnum.AJUSTE_SALIDA, -1, 0),
            // Vuelve en revisión: solo Recuperar la deja disponible.
            [OperacionInventario.Reincorporar] = new([EstadoLoteProductoEnum.BAJA],
                EstadoLoteProductoEnum.EN_REVISION, TipoMovimientoEnum.AJUSTE_ENTRADA, 0, 0),
            // Vendida o consumida solo puede ser la unidad de un cliente: al entregarse deja de ser propia.
            [OperacionInventario.EnviarAlProveedor] = new([EstadoLoteProductoEnum.DEFECTUOSO, EstadoLoteProductoEnum.EN_REVISION,
                EstadoLoteProductoEnum.VENDIDO, EstadoLoteProductoEnum.CONSUMIDO],
                EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR, TipoMovimientoEnum.SALIDA_GARANTIA_PROVEEDOR, 0, 0) { AdmiteDelCliente = true },
            [OperacionInventario.RecibirDelProveedor] = new([EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR],
                EstadoLoteProductoEnum.EN_REVISION, TipoMovimientoEnum.ENTRADA_GARANTIA_PROVEEDOR, 0, 0) { AdmiteDelCliente = true },
            [OperacionInventario.DejarAlProveedor] = new([EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR],
                EstadoLoteProductoEnum.BAJA, TipoMovimientoEnum.BAJA_PRODUCTO, 0, 0)
                { AdmiteDelCliente = true, Queda = CustodiaLoteProductoEnum.PROVEEDOR },
            [OperacionInventario.DescartarDeGarantia] = new([EstadoLoteProductoEnum.EN_REVISION],
                EstadoLoteProductoEnum.BAJA, TipoMovimientoEnum.BAJA_PRODUCTO, 0, 0) { AdmiteDelCliente = true },
            [OperacionInventario.DevolverVendida] = new([EstadoLoteProductoEnum.EN_REVISION],
                EstadoLoteProductoEnum.VENDIDO, null, 0, 0) { AdmiteDelCliente = true },
            [OperacionInventario.DevolverUsada] = new([EstadoLoteProductoEnum.EN_REVISION],
                EstadoLoteProductoEnum.CONSUMIDO, null, 0, 0) { AdmiteDelCliente = true },
            [OperacionInventario.EntregarReemplazo] = new([EstadoLoteProductoEnum.DISPONIBLE],
                EstadoLoteProductoEnum.VENDIDO, TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE, -1, 0)
        };

    public bool ParteDeReserva => Desde.Contains(EstadoLoteProductoEnum.RESERVADO);

    public static TransicionUnidad De(OperacionInventario operacion) =>
        Tabla.TryGetValue(operacion, out var transicion)
            ? transicion
            : throw new ArgumentOutOfRangeException(nameof(operacion));

    // Dónde está una unidad según su estado.
    public static CustodiaLoteProductoEnum CustodiaDe(EstadoLoteProductoEnum estado) => estado switch
    {
        EstadoLoteProductoEnum.VENDIDO or EstadoLoteProductoEnum.CONSUMIDO => CustodiaLoteProductoEnum.CLIENTE,
        EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR => CustodiaLoteProductoEnum.PROVEEDOR,
        EstadoLoteProductoEnum.BAJA => CustodiaLoteProductoEnum.FUERA_DE_CUSTODIA,
        _ => CustodiaLoteProductoEnum.LOCAL
    };
}
