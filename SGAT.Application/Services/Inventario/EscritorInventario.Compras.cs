using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed partial class EscritorInventario
{
    public const int MaximoPorLinea = 200;
    private const int MaximoGarantiaDias = 3650;

    public async Task<IReadOnlyList<int>> RecibirCompraAsync(IReadOnlyList<UnidadesCompradasDto> lineas,
        ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        ValidarContexto(contexto);
        ValidarLineas(lineas);
        var detalles = await CargarDetallesAsync(lineas, cancellationToken);
        var productos = await BloquearYCargarAsync(detalles.Values.Select(d => d.IdProducto).ToList(), cancellationToken);
        if (await CompraRecibidaAsync(lineas, detalles, contexto, cancellationToken) is { } anteriores) return anteriores;

        // Con el bloqueo tomado se vuelve a leer: otra persona pudo recibirla con otra clave.
        if ((await CargarDetallesAsync(lineas, cancellationToken)).Values.Any(d => d.Recibida))
            throw new InvalidOperationException("Esta compra ya se recibió. Consulta sus unidades.");
        await ExigirSaldosAsync(productos.Values, cancellationToken);

        var internos = new Queue<string>(
            await seriales.GenerarVariosAsync(detalles.Values.Sum(d => d.Cantidad), cancellationToken));
        var unidades = lineas.SelectMany(l => CrearUnidades(l, detalles[l.IdCompraDetalle], internos)).ToList();
        for (var i = 0; i < unidades.Count; i++)
        {
            var movimiento = NuevoMovimiento(TipoMovimientoEnum.COMPRA, contexto, i + 1);
            movimiento.IdProveedor = detalles[unidades[i].IdCompraDetalle!.Value].IdProveedor;
            Registrar(movimiento, unidades[i], productos[unidades[i].IdProducto], (1, 0));
        }
        await inventario.GuardarAsync(cancellationToken);
        return unidades.Select(u => u.IdLoteProducto).ToList();
    }

    private async Task<Dictionary<int, DetalleCompraDto>> CargarDetallesAsync(
        IReadOnlyList<UnidadesCompradasDto> lineas, CancellationToken cancellationToken)
    {
        var detalles = (await inventario.DetallesCompraAsync(lineas.Select(l => l.IdCompraDetalle).ToList(), cancellationToken))
            .ToDictionary(d => d.IdCompraDetalle);
        if (detalles.Count != lineas.Count) throw new InvalidOperationException("Alguna línea de la compra no existe.");
        foreach (var linea in lineas) ValidarDetalle(linea, detalles[linea.IdCompraDetalle]);
        return detalles;
    }

    private static IEnumerable<LoteProducto> CrearUnidades(
        UnidadesCompradasDto linea, DetalleCompraDto detalle, Queue<string> internos) =>
        Enumerable.Range(0, detalle.Cantidad).Select(i => new LoteProducto
        {
            IdProducto = detalle.IdProducto, IdCompraDetalle = detalle.IdCompraDetalle,
            NumeroLote = $"C{detalle.IdCompraDetalle}-{i + 1}", Serial = internos.Dequeue(),
            SerialFabricante = DeFabrica(linea.SerialesFabricante, i), EsIndividualizado = true, CantidadInicial = 1, CantidadDisponible = 1,
            Estado = EstadoLoteProductoEnum.DISPONIBLE, Propiedad = PropiedadLoteProductoEnum.DEL_LOCAL,
            Custodia = CustodiaLoteProductoEnum.LOCAL, CostoUnitario = detalle.CostoUnitario,
            GarantiaProveedorDias = linea.GarantiaProveedorDias, FechaIngreso = linea.FechaIngreso
        });

    private static string? DeFabrica(IReadOnlyList<string?>? lista, int indice)
    {
        var serial = lista is not null && indice < lista.Count ? lista[indice]?.Trim() : null;
        return string.IsNullOrEmpty(serial) ? null : serial;
    }

    // Al repetir se devuelven las unidades del primer intento, si los datos son los mismos.
    private async Task<IReadOnlyList<int>?> CompraRecibidaAsync(IReadOnlyList<UnidadesCompradasDto> lineas,
        Dictionary<int, DetalleCompraDto> detalles, ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        var previos = await inventario.MovimientosDeAsync(contexto.Operacion, cancellationToken);
        if (previos.Count == 0) return null;
        var esperadas = lineas.SelectMany(l => Enumerable.Range(0, detalles[l.IdCompraDetalle].Cantidad)
            .Select(i => ((int?)l.IdCompraDetalle, l.GarantiaProveedorDias, l.FechaIngreso.Date, DeFabrica(l.SerialesFabricante, i))));
        var registradas = previos.Select(m => (m.LoteProducto?.IdCompraDetalle, m.LoteProducto?.GarantiaProveedorDias ?? -1,
            m.LoteProducto?.FechaIngreso.Date ?? default, m.LoteProducto?.SerialFabricante));
        return previos.All(m => m.Tipo == TipoMovimientoEnum.COMPRA) && registradas.SequenceEqual(esperadas)
            ? previos.Select(m => m.IdLoteProducto!.Value).ToList()
            : throw OperacionDistinta();
    }

    private static void ValidarLineas(IReadOnlyList<UnidadesCompradasDto> lineas)
    {
        if (lineas.Count == 0) throw new ArgumentException("La compra no tiene productos.");
        if (lineas.DistinctBy(l => l.IdCompraDetalle).Count() != lineas.Count)
            throw new ArgumentException("Hay una línea de la compra repetida.");
        if (lineas.Any(l => l.GarantiaProveedorDias is < 0 or > MaximoGarantiaDias))
            throw new ArgumentException($"La garantía del proveedor debe estar entre 0 y {MaximoGarantiaDias} días.");
        if (lineas.Any(l => l.FechaIngreso == default))
            throw new ArgumentException("Indica la fecha en que llegó la mercancía.");
    }

    private static void ValidarDetalle(UnidadesCompradasDto linea, DetalleCompraDto detalle)
    {
        if (detalle.Cantidad > MaximoPorLinea)
            throw new ArgumentException($"Cada línea admite máximo {MaximoPorLinea} unidades.");
        if (!ImporteAttribute.EsImporte(detalle.CostoUnitario))
            throw new ArgumentException("El costo debe ser mayor o igual a 0 y tener máximo dos decimales.");
        if (linea.SerialesFabricante is { } fabrica
            && (fabrica.Count > detalle.Cantidad || fabrica.Any(s => s?.Trim().Length > 150)))
            throw new ArgumentException("Hay más seriales de fábrica que unidades, o alguno supera 150 caracteres.");
    }
}
