using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Qué destino admite una unidad enviada al proveedor. Lo usan el servicio, que decide, y la pantalla, que los ofrece.
public static class DestinosProveedor
{
    // La unidad de un cliente vuelve a él. Solo si ya recibió un reemplazo la puede conservar o descartar el local.
    public static IReadOnlyList<DestinoFisicoGarantiaProveedorEnum> Permitidos(bool recibida, bool delCliente, bool sustituida) =>
        !recibida ? [DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR]
        : delCliente && !sustituida ? [DestinoFisicoGarantiaProveedorEnum.DEVOLUCION_CLIENTE]
        : [DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL, DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA];
}
