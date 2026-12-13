using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SGAT.Application.DTOs;
using SGAT.Application.DTOs.Compras;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Web.ModelBinding;

namespace SGAT.Web.ViewModels.Compra;

public sealed class ComprasIndexViewModel
{
    [Display(Name = "Proveedor")] public int? IdProveedor { get; set; }
    [StringLength(100)] public string? Documento { get; set; }
    [DataType(DataType.Date)] public DateTime? Desde { get; set; }
    [DataType(DataType.Date)] public DateTime? Hasta { get; set; }
    public int Pagina { get; set; } = 1;

    [BindNever] public PagedResult<CompraResumenDto> Resultado { get; set; } = new();
    [BindNever] public IReadOnlyList<OpcionCompraDto> Proveedores { get; set; } = [];
    public int TotalPaginas => (int)Math.Ceiling(Resultado.TotalCount / (double)PaginacionHelper.TamanoPredeterminado);
    public bool HayFiltros => IdProveedor.HasValue || Desde.HasValue || Hasta.HasValue || !string.IsNullOrWhiteSpace(Documento);

    public FiltroComprasDto ADto() => new(IdProveedor, Documento, Desde, Hasta, Pagina);
}

public sealed class CompraFormularioViewModel
{
    public Guid Operacion { get; set; } = Guid.NewGuid();

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proveedor."), Display(Name = "Proveedor")]
    public int IdProveedor { get; set; }

    [Required(ErrorMessage = "Escribe el número del documento."), StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    [Display(Name = "Factura o remisión del proveedor")]
    public string Documento { get; set; } = "";

    [DataType(DataType.Date), Display(Name = "Fecha de la compra")] public DateTime FechaCompra { get; set; } = DateTime.Today;
    [DataType(DataType.Date), Display(Name = "Fecha de llegada")] public DateTime FechaLlegada { get; set; } = DateTime.Today;
    [StringLength(1000, ErrorMessage = "Máximo 1000 caracteres.")] public string? Observaciones { get; set; }
    [MaxLength(50, ErrorMessage = "La compra admite máximo 50 líneas.")]
    public List<LineaCompraViewModel> Lineas { get; set; } = [new()];

    [BindNever] public IReadOnlyList<OpcionCompraDto> Proveedores { get; set; } = [];
    [BindNever] public IReadOnlyList<OpcionCompraDto> Productos { get; set; } = [];

    public RegistrarCompraDto ADto() => new(Operacion, IdProveedor, Documento, FechaCompra, FechaLlegada,
        Observaciones, Lineas.Select(l => l.ADto()).ToList());
}

public sealed class LineaCompraViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un producto.")] public int IdProducto { get; set; }
    [Range(1, 200, ErrorMessage = "Entre 1 y 200 unidades.")] public int Cantidad { get; set; } = 1;
    [Importe, Range(0, 99999999.99, ErrorMessage = "Ingresa un costo válido.")] public decimal CostoUnitario { get; set; }
    [Range(0, 3650, ErrorMessage = "Entre 0 y 3650 días.")] public int GarantiaDias { get; set; }

    // Uno por renglón, en el orden de las unidades. Un renglón vacío es una unidad sin serial de fábrica.
    [PreserveString, StringLength(31000, ErrorMessage = "La lista de seriales es demasiado larga.")]
    public string? Seriales { get; set; }

    public LineaCompraDto ADto() => new(IdProducto, Cantidad, CostoUnitario, GarantiaDias, SerialesPorUnidad());

    private List<string?> SerialesPorUnidad()
    {
        var renglones = (Seriales ?? "").Split('\n').Select(s => s.Trim() is { Length: > 0 } serial ? serial : null).ToList();
        while (renglones.Count > 0 && renglones[^1] is null) renglones.RemoveAt(renglones.Count - 1);
        return renglones;
    }
}
