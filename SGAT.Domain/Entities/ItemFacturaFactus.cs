namespace SGAT.Domain.Entities;

public class ItemFacturaFactus
{
    public required string CodigoReferencia { get; set; }
    public required string Nombre { get; set; }
    public required decimal Cantidad { get; set; }
    public required decimal Precio { get; set; }
    public required string CodigoUnidadMedida { get; set; }
    public required string CodigoEstandar { get; set; }
    public List<ImpuestoFacturaFactus> Impuestos { get; set; } = new();
}
