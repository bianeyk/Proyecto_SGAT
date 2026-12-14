using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

// Los mismos nombres en la historia y en las pantallas.
public static class TextosReclamo
{
    public static string Texto(this TipoResolucionGarantiaProveedorEnum respuesta) => respuesta switch
    {
        TipoResolucionGarantiaProveedorEnum.CAMBIO_FISICO => "Cambio físico",
        TipoResolucionGarantiaProveedorEnum.REPARACION => "Reparación",
        TipoResolucionGarantiaProveedorEnum.NOTA_CREDITO => "Nota crédito",
        TipoResolucionGarantiaProveedorEnum.DEVOLUCION_DINERO => "Devolución de dinero",
        TipoResolucionGarantiaProveedorEnum.RECHAZO => "Rechazo",
        _ => respuesta.ToString()
    };

    public static string Texto(this DestinoFisicoGarantiaProveedorEnum destino) => destino switch
    {
        DestinoFisicoGarantiaProveedorEnum.RETORNO_LOCAL => "Se queda en el local, en revisión",
        DestinoFisicoGarantiaProveedorEnum.DEVOLUCION_CLIENTE => "Vuelve al cliente",
        DestinoFisicoGarantiaProveedorEnum.RETENCION_PROVEEDOR => "Se la quedó el proveedor",
        DestinoFisicoGarantiaProveedorEnum.BAJA_DEFINITIVA => "Se da de baja",
        _ => destino.ToString()
    };

    public static string Texto(this TipoSoporteGarantiaEnum tipo) => tipo switch
    {
        TipoSoporteGarantiaEnum.FACTURA => "Factura externa",
        TipoSoporteGarantiaEnum.COMPROBANTE_PAGO => "Comprobante de pago",
        TipoSoporteGarantiaEnum.ACTA_ENTREGA => "Acta de entrega",
        TipoSoporteGarantiaEnum.CONTRATO => "Contrato",
        _ => "Otro documento"
    };
}
