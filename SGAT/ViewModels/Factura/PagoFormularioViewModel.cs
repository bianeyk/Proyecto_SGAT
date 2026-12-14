using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Factura;

namespace SGAT.Web.ViewModels.Factura;

public sealed class PagoFormularioViewModel
{
    [Importe, Range(0.01, 9999999999.99, ErrorMessage = "Ingresa un valor mayor que 0.")]
    [Display(Name = "Valor")]
    public decimal Abono { get; set; }

    [DataType(DataType.Date), Display(Name = "Fecha del pago")]
    public DateTime Fecha { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Selecciona el medio de pago."), Display(Name = "Medio de pago")]
    public string Metodo { get; set; } = "";

    [StringLength(100, ErrorMessage = "La referencia admite máximo 100 caracteres.")]
    public string? Referencia { get; set; }

    [StringLength(255, ErrorMessage = "La observación admite máximo 255 caracteres."), Display(Name = "Observación")]
    public string? Observacion { get; set; }

    public decimal SaldoVisto { get; set; }

    // Datos para mostrar. No se leen del formulario.
    [BindNever]
    public PagosFacturaDto? Factura { get; set; }

    [BindNever]
    public decimal Saldo { get; set; }

    [BindNever]
    public DateTime Desde { get; set; }

    // Id de la factura o de la orden que se paga.
    public RegistrarPagoDto ADto(int id) =>
        new(id, Abono, Fecha, Metodo, Referencia, Observacion, SaldoVisto);
}
