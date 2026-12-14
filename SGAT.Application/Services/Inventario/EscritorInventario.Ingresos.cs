using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed partial class EscritorInventario
{
    public const int MaximoIngresoPropio = 50;

    public async Task<IReadOnlyList<int>> IngresarPropiasAsync(
        UnidadesPropiasDto ingreso, ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        ValidarContexto(contexto);
        ValidarIngreso(ingreso);
        var productos = await BloquearYCargarAsync([ingreso.IdProducto], cancellationToken);
        if (!productos.TryGetValue(ingreso.IdProducto, out var producto) || !producto.Activo)
            throw new InvalidOperationException("El producto no existe o está inactivo.");
        if (await IngresoRegistradoAsync(ingreso, contexto, cancellationToken) is { } anteriores) return anteriores;
        await ExigirSerialesLibresAsync(ingreso, cancellationToken);
        await ExigirSaldosAsync(productos.Values, cancellationToken);

        var internos = await seriales.GenerarVariosAsync(ingreso.Cantidad, cancellationToken);
        var unidades = internos.Select((serial, i) => CrearPropia(ingreso, contexto, serial, i)).ToList();
        for (var i = 0; i < unidades.Count; i++)
            Registrar(NuevoMovimiento(TipoMovimientoEnum.INGRESO_PROPIO, contexto, i + 1), unidades[i], producto, (0, 0));
        await inventario.GuardarAsync(cancellationToken);
        return unidades.Select(u => u.IdLoteProducto).ToList();
    }

    // Sin compra no hay garantía del proveedor.
    private static LoteProducto CrearPropia(
        UnidadesPropiasDto ingreso, ContextoInventarioDto contexto, string serial, int indice) => new()
    {
        IdProducto = ingreso.IdProducto, NumeroLote = $"P{contexto.Operacion:N}-{indice + 1}", Serial = serial,
        SerialFabricante = DeFabrica(ingreso.SerialesFabricante, indice), EsIndividualizado = true,
        CantidadInicial = 1, CantidadDisponible = 0, Estado = EstadoLoteProductoEnum.EN_REVISION,
        Propiedad = PropiedadLoteProductoEnum.DEL_LOCAL, Custodia = CustodiaLoteProductoEnum.LOCAL,
        CostoUnitario = ingreso.CostoUnitario, Observaciones = contexto.Motivo.Trim()
    };

    // Una unidad ya vendida puede volver como retoma, pero una misma pieza no puede estar dos veces en el local.
    private async Task ExigirSerialesLibresAsync(UnidadesPropiasDto ingreso, CancellationToken cancellationToken)
    {
        var escritos = Enumerable.Range(0, ingreso.Cantidad).Select(i => DeFabrica(ingreso.SerialesFabricante, i))
            .OfType<string>().ToList();
        if (escritos.Distinct(StringComparer.OrdinalIgnoreCase).Count() != escritos.Count)
            throw new ArgumentException("Hay un serial de fábrica repetido.");
        if (await inventario.SerialPropioAsync(ingreso.IdProducto, escritos, cancellationToken) is { } repetido)
            throw new InvalidOperationException($"El serial de fábrica {repetido} ya está en el inventario.");
    }

    private async Task<IReadOnlyList<int>?> IngresoRegistradoAsync(
        UnidadesPropiasDto ingreso, ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        var previos = await inventario.MovimientosDeAsync(contexto.Operacion, cancellationToken);
        if (previos.Count == 0) return null;
        var esperadas = Enumerable.Range(0, ingreso.Cantidad).Select(i => DeFabrica(ingreso.SerialesFabricante, i));
        return previos.All(m => m.Tipo == TipoMovimientoEnum.INGRESO_PROPIO && m.IdProducto == ingreso.IdProducto
                && m.CostoUnitarioAplicado == ingreso.CostoUnitario && m.Observacion == contexto.Motivo.Trim())
            && previos.Select(m => m.LoteProducto?.SerialFabricante).SequenceEqual(esperadas)
                ? previos.Select(m => m.IdLoteProducto!.Value).ToList()
                : throw OperacionDistinta();
    }

    private static void ValidarIngreso(UnidadesPropiasDto ingreso)
    {
        if (ingreso.Cantidad is < 1 or > MaximoIngresoPropio)
            throw new ArgumentException($"La cantidad debe estar entre 1 y {MaximoIngresoPropio}.");
        if (!ImporteAttribute.EsImporte(ingreso.CostoUnitario) || ingreso.CostoUnitario > 99999999.99m)
            throw new ArgumentException("El costo debe estar entre 0 y 99.999.999,99, con máximo dos decimales.");
        if (ingreso.SerialesFabricante.Count > ingreso.Cantidad || ingreso.SerialesFabricante.Any(s => s?.Trim().Length > 150))
            throw new ArgumentException("Hay más seriales de fábrica que unidades, o alguno supera 150 caracteres.");
    }
}
