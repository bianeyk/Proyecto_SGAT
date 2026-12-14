namespace SGAT.Application.DTOs.OrdenServicio;

public sealed record FacturaOrdenDto(int IdFactura, string Numero, string Estado, decimal Subtotal, decimal Total, decimal Saldo)
{
    public bool Vigente => Estado != "ANULADA";
}
