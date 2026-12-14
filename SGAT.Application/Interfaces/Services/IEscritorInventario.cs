using SGAT.Application.DTOs.Inventario;

namespace SGAT.Application.Interfaces.Services;

// Único punto que cambia unidades, saldos y movimientos (RF-INV-16).
// Trabaja dentro de la transacción activa de quien lo llama, que es quien la confirma.
// Orden de bloqueos: orden, factura y, al final, productos, que los toma este servicio.
// Quien lo llama no debe tener cambios sin guardar en productos ni unidades.
public interface IEscritorInventario
{
    // Devuelve las unidades creadas. Al repetir la operación devuelve las mismas.
    Task<IReadOnlyList<int>> RecibirCompraAsync(
        IReadOnlyList<UnidadesCompradasDto> lineas, ContextoInventarioDto contexto, CancellationToken cancellationToken);

    // Devuelve las unidades creadas, en revisión. Al repetir la operación devuelve las mismas.
    Task<IReadOnlyList<int>> IngresarPropiasAsync(
        UnidadesPropiasDto ingreso, ContextoInventarioDto contexto, CancellationToken cancellationToken);

    // La unidad de un cliente pasa a ser del negocio. No suma existencias: queda en revisión, o donde ya esté.
    Task RecibirPropiedadAsync(int idLoteProducto, ContextoInventarioDto contexto, CancellationToken cancellationToken);

    Task AplicarAsync(OperacionInventario operacion, IReadOnlyList<UnidadInventarioDto> unidades,
        ContextoInventarioDto contexto, CancellationToken cancellationToken);
}
