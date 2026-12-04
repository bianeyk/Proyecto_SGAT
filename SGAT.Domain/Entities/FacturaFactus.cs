namespace SGAT.Domain.Entities;

public class FacturaFactus
{
    public required string CodigoReferencia { get; set; }
    public required ClienteFacturaFactus Cliente { get; set; }
    public List<PagoFacturaFactus> Pagos { get; set; } = new();
    public List<ItemFacturaFactus> Items { get; set; } = new();
}
