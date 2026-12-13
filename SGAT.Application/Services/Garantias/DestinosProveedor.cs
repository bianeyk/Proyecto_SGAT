using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Qué destino admite una unidad enviada al proveedor. Lo usan el servicio, que decide, y la pantalla, que los ofrece.
// Sin destino registrado sigue retenida temporalmente: no es una baja.
public static class DestinosProveedor
{
    // Manda de quién es la unidad ahora, no de dónde salió el reclamo. La del cliente nunca se da de baja.
    public static IReadOnlyList<DestinoFisicoGarantiaProveedorEnum> Permitidos(
        bool recibida, PropiedadLoteProductoEnum? propiedad, bool compensada, bool esAdministrador) =>
        (recibida, propiedad == PropiedadLoteProductoEnum.DEL_LOCAL) switch
        {
            (true, false) => [DestinoFisicoGarantiaProveedorEnum.DEVOLUCION_CLIENTE],
            (true, true) => esAdministrador
                ? [DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL, DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA]
                : [DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL],
            (false, true) when compensada || esAdministrador => [DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR],
            _ => []
        };

    // Cuenta lo que ya llegó, no lo que el proveedor prometió en su respuesta.
    public static bool Compensada(TipoResolucionGarantiaProveedorEnum? respuesta, int? idUnidadNueva, decimal? valorRecuperado) =>
        respuesta switch
        {
            TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO => idUnidadNueva.HasValue,
            TipoResolucionGarantiaProveedorEnum.NOTA_CREDITO or TipoResolucionGarantiaProveedorEnum.DEVOLUCION_DINERO => valorRecuperado > 0,
            _ => false
        };

    // Que el proveedor se la quede sin dar nada a cambio es, para el negocio, una baja definitiva.
    public static bool EsBaja(DestinoFisicoGarantiaProveedorEnum? destino, bool compensada) =>
        destino == DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA
        || (destino == DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR && !compensada);
}
