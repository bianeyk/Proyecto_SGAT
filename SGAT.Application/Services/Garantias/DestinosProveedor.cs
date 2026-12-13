using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Qué destino admite una unidad enviada al proveedor. Lo usan el servicio, que decide, y la pantalla, que los ofrece.
public static class DestinosProveedor
{
    // Manda de quién es la unidad ahora, no de dónde salió el reclamo: la del cliente vuelve a él.
    public static IReadOnlyList<DestinoFisicoGarantiaProveedorEnum> Permitidos(
        bool recibida, PropiedadLoteProductoEnum? propiedad, TipoResolucionGarantiaProveedorEnum? respuesta, bool puedeDarDeBaja) =>
        !recibida ? puedeDarDeBaja || Compensa(respuesta) ? [DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR] : []
        : propiedad != PropiedadLoteProductoEnum.DEL_LOCAL ? [DestinoFisicoGarantiaProveedorEnum.DEVOLUCION_CLIENTE]
        : puedeDarDeBaja ? [DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL, DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA]
        : [DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL];

    // Si el proveedor se la queda sin dar nada a cambio, para el negocio es una baja.
    private static bool Compensa(TipoResolucionGarantiaProveedorEnum? respuesta) =>
        respuesta is TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO or TipoResolucionGarantiaProveedorEnum.NOTA_CREDITO
            or TipoResolucionGarantiaProveedorEnum.DEVOLUCION_DINERO;
}
