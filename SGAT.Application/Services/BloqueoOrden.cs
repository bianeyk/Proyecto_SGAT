using SGAT.Application.Interfaces.Transactions;

namespace SGAT.Application.Services;

internal static class BloqueoOrden
{
    // Quien necesite varios los toma en este orden: orden, factura (o compra), productos y numeración.
    public static string Factura(int idFactura) => $"factura:{idFactura}";
    public const string NumeracionFacturas = "factura:numeracion";
    public static string Producto(int idProducto) => $"inventario:producto:{idProducto}";

    // El mensaje original trae el nombre interno del recurso: no es para el usuario.
    public static async Task TomarAsync(this IAppLockManager bloqueos, string recurso)
    {
        try
        {
            await bloqueos.AcquireLockAsync(recurso);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException("Otra persona está cambiando estos datos. Inténtalo de nuevo.", ex);
        }
    }
}
