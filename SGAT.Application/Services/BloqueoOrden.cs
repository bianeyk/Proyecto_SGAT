using SGAT.Application.Interfaces.Transactions;

namespace SGAT.Application.Services;

internal static class BloqueoOrden
{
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
