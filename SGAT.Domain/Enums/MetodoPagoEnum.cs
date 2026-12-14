namespace SGAT.SGAT.Domain.Enums
{
    public enum MetodoPagoEnum
    {
        EFECTIVO,
        TRANSFERENCIA,
        // Solo en facturas anteriores. Las nuevas distinguen débito y crédito.
        TARJETA,
        OTRO,
        TARJETA_DEBITO,
        TARJETA_CREDITO
    }
}
