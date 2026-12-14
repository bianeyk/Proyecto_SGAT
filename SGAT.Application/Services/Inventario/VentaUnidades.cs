using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Application.Services.Garantias;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed class VentaUnidades(
    IInventarioRepository inventario, IEscritorInventario escritor, IFacturaRepository facturas,
    ITransactionManager transacciones, IAppLockManager bloqueos, IPoliticaGarantia politica) : IVentaUnidades
{
    public Task<IReadOnlyList<UnidadDisponibleDto>> DisponiblesAsync(int idProducto, CancellationToken cancellationToken) =>
        inventario.DisponiblesAsync(idProducto, cancellationToken);

    public Task<int?> FacturaDeOperacionAsync(Guid operacion, CancellationToken cancellationToken) =>
        inventario.FacturaDeOperacionAsync(operacion, cancellationToken);

    public async Task ReservarAsync(
        Factura factura, ReservaVentaDto reserva, Func<Task> persistir, CancellationToken cancellationToken)
    {
        var detalles = factura.Detalles.Where(EsProducto).ToList();
        var elegidas = detalles.Zip(reserva.Elegidas, (detalle, unidad) => (Detalle: detalle, Unidad: unidad)).ToList();
        var productos = elegidas.GroupBy(e => e.Detalle.IdProducto!.Value).OrderBy(g => g.Key).ToList();
        // Antes de elegir, para que dos ventas a la vez no tomen la misma unidad.
        foreach (var producto in productos) await bloqueos.TomarAsync(BloqueoOrden.Producto(producto.Key));
        if (await inventario.FacturaDeOperacionAsync(reserva.Operacion, cancellationToken) is not null)
            throw new InvalidOperationException("Esta factura ya se registró. Consúltala en la lista.");
        foreach (var producto in productos)
            Asignar(producto.ToList(), await inventario.DisponiblesAsync(producto.Key, cancellationToken));

        await persistir();
        await escritor.AplicarAsync(OperacionInventario.Reservar, Unidades(detalles),
            new(reserva.Operacion, reserva.Usuario, $"Reserva para la factura {factura.NumeroFactura}"), cancellationToken);
    }

    private static void Asignar(
        List<(FacturaDetalle Detalle, int? Unidad)> pedidas, IReadOnlyList<UnidadDisponibleDto> disponibles)
    {
        if (pedidas.Count > disponibles.Count)
            throw new InvalidOperationException(
                $"Solo hay {disponibles.Count} unidades disponibles de {pedidas[0].Detalle.Descripcion}.");
        var escogidas = pedidas.Where(p => p.Unidad.HasValue).Select(p => p.Unidad!.Value).ToList();
        if (escogidas.Distinct().Count() != escogidas.Count
            || escogidas.Except(disponibles.Select(d => d.IdLoteProducto)).Any())
            throw new InvalidOperationException(
                $"Una unidad elegida de {pedidas[0].Detalle.Descripcion} ya no está disponible. Vuelve a seleccionarla.");
        var libres = new Queue<int>(disponibles.Select(d => d.IdLoteProducto).Except(escogidas));
        foreach (var (detalle, unidad) in pedidas) detalle.IdLoteProducto = unidad ?? libres.Dequeue();
    }

    public async Task LiberarAsync(Factura factura, string usuario, CancellationToken cancellationToken)
    {
        var reservadas = Reservadas(factura);
        if (reservadas.Count > 0)
            await escritor.AplicarAsync(OperacionInventario.LiberarReserva, Unidades(reservadas),
                new(Guid.NewGuid(), usuario, $"Factura {factura.NumeroFactura} anulada"), cancellationToken);
    }

    public async Task EntregarAsync(int idFactura, string usuario, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(usuario)) throw new ArgumentException("Usuario no válido.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await bloqueos.TomarAsync(BloqueoOrden.Factura(idFactura));
        var factura = await facturas.GetConDetallesAsync(idFactura) ?? throw new KeyNotFoundException("Factura no encontrada.");
        if (factura.Estado == EstadoFacturaEnum.ANULADA)
            throw new InvalidOperationException("La factura está anulada y no se puede entregar.");
        // Entregada ya no se podría anular, y la DIAN todavía puede rechazarla.
        if (factura.FacturaElectronicaSolicitada && factura.EstadoFacturaFactus != "VALIDADA")
            throw new InvalidOperationException("La factura electrónica todavía no está validada. Reinténtala o anúlala antes de entregar.");
        var reservadas = Reservadas(factura);
        if (reservadas.Count == 0)
            throw new InvalidOperationException("La factura no tiene productos por entregar.");
        if (factura.GarantiaDias <= 0 && reservadas.Any(d => d.GarantiaDias is null))
            throw new InvalidOperationException("La factura no tiene días de garantía. Defínelos antes de entregar: vender sin garantía no está autorizado.");
        IniciarGarantias(factura, reservadas);
        await escritor.AplicarAsync(OperacionInventario.EntregarVenta, Unidades(reservadas),
            new(Guid.NewGuid(), usuario, $"Entrega de la factura {factura.NumeroFactura}"), cancellationToken);
        await transaccion.CommitAsync();
    }

    // Una garantía por unidad, desde la entrega y con los días de su línea (RF-FAC-07). Se guarda con la entrega:
    // como una unidad entregada ya no está reservada, repetirla no crea otra.
    // Una factura anterior pudo guardar menos días que el mínimo: al entregar se respeta el mínimo.
    private void IniciarGarantias(Factura factura, IEnumerable<FacturaDetalle> entregadas)
    {
        var inicio = GestionGarantiasService.AhoraColombia();
        foreach (var detalle in entregadas)
        {
            detalle.GarantiaDias = politica.Predeterminado(detalle.Producto?.Condicion, detalle.GarantiaDias ?? factura.GarantiaDias);
            detalle.GarantiasCliente.Add(new GarantiaCliente
            {
                IdFacturaDetalle = detalle.IdFacturaDetalle, IdLoteProducto = detalle.IdLoteProducto,
                Condicion = detalle.Producto?.Condicion, FechaInicio = inicio,
                GarantiaDias = detalle.GarantiaDias.Value, Estado = EstadoGarantiaEnum.ACTIVA
            });
        }
    }

    private static bool EsProducto(FacturaDetalle detalle) => detalle.Tipo == "PRODUCTO";

    private static List<FacturaDetalle> Reservadas(Factura factura) =>
        factura.Detalles.Where(d => d.LoteProducto?.Estado == EstadoLoteProductoEnum.RESERVADO).ToList();

    private static List<UnidadInventarioDto> Unidades(IEnumerable<FacturaDetalle> detalles) =>
        detalles.Select(d => new UnidadInventarioDto(d.IdLoteProducto!.Value, d.IdFacturaDetalle)).ToList();
}
