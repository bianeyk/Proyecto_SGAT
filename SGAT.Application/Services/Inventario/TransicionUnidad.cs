using SGAT.Application.DTOs.Inventario;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

// Qué exige y qué deja cada operación. Los deltas son sobre los saldos del producto, por unidad.
internal sealed record TransicionUnidad(
    EstadoLoteProductoEnum Desde, EstadoLoteProductoEnum Hasta, TipoMovimientoEnum Movimiento,
    int Actual, int Reservado, bool SaleAlCliente)
{
    private static readonly IReadOnlyDictionary<OperacionInventario, TransicionUnidad> Tabla =
        new Dictionary<OperacionInventario, TransicionUnidad>
        {
            [OperacionInventario.Reservar] = new(EstadoLoteProductoEnum.DISPONIBLE,
                EstadoLoteProductoEnum.RESERVADO, TipoMovimientoEnum.RESERVA, 0, 1, false),
            [OperacionInventario.LiberarReserva] = new(EstadoLoteProductoEnum.RESERVADO,
                EstadoLoteProductoEnum.DISPONIBLE, TipoMovimientoEnum.LIBERACION_RESERVA, 0, -1, false),
            [OperacionInventario.ConsumirEnOrden] = new(EstadoLoteProductoEnum.RESERVADO,
                EstadoLoteProductoEnum.CONSUMIDO, TipoMovimientoEnum.CONSUMO_SERVICIO, -1, -1, true),
            [OperacionInventario.BloquearDefecto] = new(EstadoLoteProductoEnum.RESERVADO,
                EstadoLoteProductoEnum.DEFECTUOSO, TipoMovimientoEnum.BLOQUEO_DEFECTO, -1, -1, false),
            [OperacionInventario.EntregarVenta] = new(EstadoLoteProductoEnum.RESERVADO,
                EstadoLoteProductoEnum.VENDIDO, TipoMovimientoEnum.VENTA, -1, -1, true)
        };

    public static TransicionUnidad De(OperacionInventario operacion) =>
        Tabla.TryGetValue(operacion, out var transicion)
            ? transicion
            : throw new ArgumentOutOfRangeException(nameof(operacion));
}
