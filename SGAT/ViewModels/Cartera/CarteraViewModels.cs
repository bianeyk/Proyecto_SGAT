using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Cartera;
using SGAT.Web.ViewModels.Factura;

namespace SGAT.Web.ViewModels.Cartera;

public sealed record CarteraIndexViewModel(CarteraDto Cartera, string? Cliente, int Pagina, int Paginas);

public sealed class CreditoViewModel
{
    [Required(ErrorMessage = "Elige el vencimiento del crédito."), DataType(DataType.Date), Display(Name = "Vencimiento")]
    public DateTime? Vencimiento { get; set; }

    [StringLength(500, ErrorMessage = "Las observaciones admiten máximo 500 caracteres."), Display(Name = "Observaciones del crédito")]
    public string? Observaciones { get; set; }

    [Importe]
    public decimal SaldoVisto { get; set; }
}

public sealed class VencimientoViewModel
{
    [Required(ErrorMessage = "Elige el nuevo vencimiento."), DataType(DataType.Date), Display(Name = "Nuevo vencimiento")]
    public DateTime? Vencimiento { get; set; }

    [Required(ErrorMessage = "Escribe el motivo del cambio."), StringLength(500, ErrorMessage = "El motivo admite máximo 500 caracteres.")]
    public string? Motivo { get; set; }

    public DateTime? VencimientoVisto { get; set; }

    // Primer día que admite. No se lee del formulario.
    [BindNever]
    public DateTime Desde { get; set; }

    public CambiarVencimientoDto ADto() => new(Vencimiento!.Value, Motivo, VencimientoVisto);
}

public sealed class CuentaOrdenViewModel
{
    public required CuentaOrdenDto Cuenta { get; init; }
    public required PagoFormularioViewModel Pago { get; init; }
}
