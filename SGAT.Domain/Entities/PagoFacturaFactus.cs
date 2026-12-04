namespace SGAT.Domain.Entities;

public class PagoFacturaFactus
{
    public required string FormaPago { get; set; }
    public required string CodigoMetodoPago { get; set; }
    public required decimal Monto { get; set; }
}
