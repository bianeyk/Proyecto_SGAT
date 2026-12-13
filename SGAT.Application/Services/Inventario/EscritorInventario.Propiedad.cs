using SGAT.Application.DTOs.Inventario;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed partial class EscritorInventario
{
    // Cambia de dueño sin cambiar de identidad: conserva serial, compra, proveedor y movimientos (RF-INV-13).
    public async Task RecibirPropiedadAsync(
        int idLoteProducto, ContextoInventarioDto contexto, CancellationToken cancellationToken)
    {
        ValidarContexto(contexto);
        var productos = await BloquearYCargarAsync(
            await inventario.ProductosDeAsync([idLoteProducto], cancellationToken), cancellationToken);
        if (await YaAplicadaAsync(TipoMovimientoEnum.INGRESO_PROPIO, [new(idLoteProducto)], contexto, cancellationToken)) return;
        var unidad = (await inventario.CargarUnidadesAsync([idLoteProducto], cancellationToken)).SingleOrDefault()
            ?? throw new InvalidOperationException("La unidad no existe.");
        await ExigirSaldosAsync(productos.Values, cancellationToken);
        ExigirDelCliente(unidad);
        if (unidad.SerialFabricante is { } serial
            && await inventario.SerialPropioAsync(unidad.IdProducto, [serial], cancellationToken) is not null)
            throw new InvalidOperationException($"El serial de fábrica {serial} ya está en el inventario, en otra unidad.");

        if (unidad.Custodia == CustodiaLoteProductoEnum.CLIENTE)
        {
            unidad.Estado = EstadoLoteProductoEnum.EN_REVISION;
            unidad.Custodia = CustodiaLoteProductoEnum.LOCAL;
        }
        unidad.Propiedad = PropiedadLoteProductoEnum.DEL_LOCAL;
        Registrar(NuevoMovimiento(TipoMovimientoEnum.INGRESO_PROPIO, contexto, 1), unidad, productos[unidad.IdProducto], (0, 0));
        await inventario.GuardarAsync(cancellationToken);
    }

    private static void ExigirDelCliente(LoteProducto unidad)
    {
        if (!unidad.EsIndividualizado || unidad.Propiedad != PropiedadLoteProductoEnum.DEL_CLIENTE
            || unidad.Estado is not { } estado || unidad.Custodia != TransicionUnidad.CustodiaDe(estado)
            || estado is not (EstadoLoteProductoEnum.VENDIDO or EstadoLoteProductoEnum.CONSUMIDO
                or EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR or EstadoLoteProductoEnum.EN_REVISION))
            throw new InvalidOperationException(
                $"La unidad {unidad.Serial ?? unidad.NumeroLote} ya es del negocio o no se puede recibir. Recarga la página.");
    }
}
