using SGAT.Application.DTOs.Inventario;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

// Qué exige y qué deja cada operación. Los deltas son sobre los saldos del producto, por unidad.
// Sin movimiento, la operación no cambia cantidades y la registra quien la pide.
internal sealed record TransicionUnidad(
    IReadOnlyList<EstadoLoteProductoEnum> Desde, EstadoLoteProductoEnum Hasta, TipoMovimientoEnum? Movimiento,
    int Actual, int Reservado)
{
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
                EstadoLoteProductoEnum.EN_REVISION, TipoMovimientoEnum.AJUSTE_ENTRADA, 0, 0)
        };

    public bool ParteDeReserva => Desde.Contains(EstadoLoteProductoEnum.RESERVADO);

    public static TransicionUnidad De(OperacionInventario operacion) =>
        Tabla.TryGetValue(operacion, out var transicion)
            ? transicion
            : throw new ArgumentOutOfRangeException(nameof(operacion));

    // Dónde está una unidad propia según su estado.
    public static CustodiaLoteProductoEnum CustodiaDe(EstadoLoteProductoEnum estado) => estado switch
    {
        EstadoLoteProductoEnum.VENDIDO or EstadoLoteProductoEnum.CONSUMIDO => CustodiaLoteProductoEnum.CLIENTE,
        EstadoLoteProductoEnum.BAJA => CustodiaLoteProductoEnum.FUERA_DE_CUSTODIA,
        _ => CustodiaLoteProductoEnum.LOCAL
    };
}
