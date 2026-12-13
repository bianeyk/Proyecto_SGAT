using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed partial class EscritorInventario(
    IInventarioRepository inventario, IAppLockManager bloqueos, ISerialInternoGarantias seriales) : IEscritorInventario
{
    private const int MaximoMotivo = 255;

    public async Task AplicarAsync(OperacionInventario operacion, IReadOnlyList<UnidadInventarioDto> unidades,
        ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        ValidarContexto(contexto);
        ValidarUnidades(operacion, unidades, contexto);
        var transicion = TransicionUnidad.De(operacion);
        var ids = unidades.Select(u => u.IdLoteProducto).ToList();
        var productos = await BloquearYCargarAsync(
            await inventario.ProductosDeAsync(ids, cancellationToken), cancellationToken);
        if (transicion.Movimiento is { } previo && await YaAplicadaAsync(previo, unidades, contexto, cancellationToken)) return;

        var cargadas = (await inventario.CargarUnidadesAsync(ids, cancellationToken)).ToDictionary(u => u.IdLoteProducto);
        if (cargadas.Count != ids.Count) throw new InvalidOperationException("Alguna de las unidades no existe.");
        await ExigirSaldosAsync(productos.Values, cancellationToken);
        if (transicion.ParteDeReserva) await ExigirReservaPropiaAsync(unidades, contexto, cancellationToken);

        for (var i = 0; i < unidades.Count; i++)
        {
            var unidad = cargadas[unidades[i].IdLoteProducto];
            var producto = productos[unidad.IdProducto];
            CambiarEstado(unidad, producto, transicion);
            if (transicion.Movimiento is not { } tipo) continue;
            var movimiento = NuevoMovimiento(tipo, contexto, i + 1);
            movimiento.IdFacturaDetalle = unidades[i].IdFacturaDetalle;
            movimiento.IdGarantiaProveedor = unidades[i].IdGarantiaProveedor;
            Registrar(movimiento, unidad, producto, (transicion.Actual, transicion.Reservado));
        }
        await inventario.GuardarAsync(cancellationToken);
    }

    private static void CambiarEstado(LoteProducto unidad, Producto producto, TransicionUnidad transicion)
    {
        if (!unidad.EsIndividualizado || unidad.Estado is not { } actual || !transicion.Desde.Contains(actual)
            || (unidad.Propiedad != PropiedadLoteProductoEnum.DEL_LOCAL && !transicion.AdmiteDelCliente)
            || unidad.Custodia != TransicionUnidad.CustodiaDe(actual))
            throw new InvalidOperationException(
                $"La unidad {unidad.Serial ?? unidad.NumeroLote} de {producto.Nombre} no está {string.Join(" o ", transicion.Desde)}. Recarga la página.");

        unidad.Estado = transicion.Hasta;
        unidad.CantidadDisponible = transicion.Hasta == EstadoLoteProductoEnum.DISPONIBLE ? 1 : 0;
        unidad.Custodia = transicion.Queda ?? TransicionUnidad.CustodiaDe(transicion.Hasta);
        if (unidad.Custodia == CustodiaLoteProductoEnum.CLIENTE) unidad.Propiedad = PropiedadLoteProductoEnum.DEL_CLIENTE;
    }

    private static MovimientoInventario NuevoMovimiento(TipoMovimientoEnum tipo, ContextoInventarioDto contexto, int linea) => new()
    {
        Tipo = tipo, Cantidad = 1, IdUsuario = contexto.Usuario, IdOrdenServicio = contexto.IdOrdenServicio,
        IdProveedor = contexto.IdProveedor, IdOperacion = contexto.Operacion, NumeroLinea = linea,
        Observacion = contexto.Motivo.Trim()
    };

    // Saldo y movimiento se anotan juntos, para que el kardex siempre explique el saldo.
    private void Registrar(MovimientoInventario movimiento, LoteProducto unidad, Producto producto, (int Actual, int Reservado) cambio)
    {
        movimiento.IdProducto = producto.IdProducto;
        movimiento.LoteProducto = unidad;
        movimiento.CostoUnitarioAplicado = unidad.CostoUnitario;
        movimiento.StockAnterior = producto.StockActual;
        producto.StockActual += cambio.Actual;
        producto.StockReservado += cambio.Reservado;
        movimiento.StockNuevo = producto.StockActual;
        inventario.Agregar(movimiento);
    }

    // Siempre en orden de producto, para que dos operaciones con los mismos no se esperen entre sí.
    private async Task<Dictionary<int, Producto>> BloquearYCargarAsync(
        IReadOnlyCollection<int> idsProducto, CancellationToken cancellationToken)
    {
        foreach (var id in idsProducto.Distinct().Order())
            await bloqueos.TomarAsync(BloqueoOrden.Producto(id));
        return (await inventario.CargarProductosAsync(idsProducto, cancellationToken)).ToDictionary(p => p.IdProducto);
    }

    // Un saldo que no coincide con las unidades se informa, no se corrige (RF-INV-03).
    private async Task ExigirSaldosAsync(IEnumerable<Producto> productos, CancellationToken cancellationToken)
    {
        foreach (var producto in productos)
        {
            var real = await inventario.ContarUnidadesAsync(producto.IdProducto, cancellationToken);
            if (producto.StockActual != real.Actual || producto.StockReservado != real.Reservado)
                throw new InvalidOperationException(
                    $"El saldo de {producto.Nombre} no coincide con sus unidades. Revisa la diferencia antes de moverlo.");
        }
    }

    // Una orden no libera ni entrega lo que apartó otra, ni una factura lo de otra.
    private async Task ExigirReservaPropiaAsync(IReadOnlyList<UnidadInventarioDto> unidades,
        ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        var reservas = (await inventario.ReservasDeAsync(unidades.Select(u => u.IdLoteProducto).ToList(), cancellationToken))
            .ToDictionary(r => r.IdLoteProducto);
        if (unidades.Any(u => !reservas.TryGetValue(u.IdLoteProducto, out var reserva)
                || reserva.IdOrdenServicio != contexto.IdOrdenServicio || reserva.IdFacturaDetalle != u.IdFacturaDetalle))
            throw new InvalidOperationException("Alguna unidad está reservada para otra orden o factura.");
    }

    private async Task<bool> YaAplicadaAsync(TipoMovimientoEnum tipo, IReadOnlyList<UnidadInventarioDto> unidades,
        ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        var previos = await inventario.MovimientosDeAsync(contexto.Operacion, cancellationToken);
        if (previos.Count == 0) return false;
        var registradas = previos.Select(m => (m.IdLoteProducto, m.IdFacturaDetalle, m.IdGarantiaProveedor)).Order();
        var pedidas = unidades.Select(u => ((int?)u.IdLoteProducto, u.IdFacturaDetalle, u.IdGarantiaProveedor)).Order();
        return previos.All(m => m.Tipo == tipo && m.IdOrdenServicio == contexto.IdOrdenServicio) && registradas.SequenceEqual(pedidas)
            ? true
            : throw OperacionDistinta();
    }

    private static InvalidOperationException OperacionDistinta() =>
        new("La operación ya se registró con otros datos. Consulta los movimientos antes de repetirla.");

    private static void ValidarUnidades(
        OperacionInventario operacion, IReadOnlyList<UnidadInventarioDto> unidades, ContextoInventarioDto contexto)
    {
        if (unidades.Count == 0 || unidades.DistinctBy(u => u.IdLoteProducto).Count() != unidades.Count)
            throw new ArgumentException("Selecciona al menos una unidad, sin repetirlas.");
        var conOrden = contexto.IdOrdenServicio.HasValue;
        var conFactura = unidades.All(u => u.IdFacturaDetalle.HasValue);
        var valida = operacion switch
        {
            OperacionInventario.ConsumirEnOrden => conOrden,
            OperacionInventario.EntregarVenta => conFactura && !conOrden,
            OperacionInventario.Reservar or OperacionInventario.LiberarReserva or OperacionInventario.BloquearDefecto =>
                conOrden || conFactura,
            OperacionInventario.EntregarReemplazo => unidades.All(u => u.IdFacturaDetalle is null),
            OperacionInventario.EnviarAlProveedor or OperacionInventario.RecibirDelProveedor
                or OperacionInventario.DejarAlProveedor or OperacionInventario.DescartarDeGarantia
                or OperacionInventario.DevolverVendida or OperacionInventario.DevolverUsada =>
                !conOrden && unidades.All(u => u.IdGarantiaProveedor.HasValue),
            _ => !conOrden && unidades.All(u => u.IdFacturaDetalle is null)
        };
        if (!valida) throw new ArgumentException("La orden, la factura o el reclamo indicado no corresponde a la operación.");
    }

    private static void ValidarContexto(ContextoInventarioDto contexto)
    {
        if (contexto.Operacion == Guid.Empty || string.IsNullOrWhiteSpace(contexto.Usuario))
            throw new ArgumentException("La operación de inventario exige un identificador y un responsable.");
        if (string.IsNullOrWhiteSpace(contexto.Motivo) || contexto.Motivo.Trim().Length > MaximoMotivo)
            throw new ArgumentException($"La operación de inventario exige un motivo de máximo {MaximoMotivo} caracteres.");
    }
}
