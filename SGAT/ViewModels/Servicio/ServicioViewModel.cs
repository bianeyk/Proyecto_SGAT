using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.DTOs.Servicio;

namespace SGAT.Web.ViewModels.Servicio;

public sealed class ServicioViewModel
{
    public int IdServicio { get; set; }
    [Required(ErrorMessage = "Escribe el nombre del servicio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Nombre { get; set; } = "";
    [StringLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }
    [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio debe estar entre 0 y 99.999.999,99.")]
    [Display(Name = "Precio de referencia")]
    public decimal? PrecioBase { get; set; }
    [Range(1, 3650, ErrorMessage = "La garantía debe estar entre {1} y {2} días.")]
    [Display(Name = "Garantía (días)")]
    public int? GarantiaDias { get; set; }
    public bool Activo { get; set; } = true;

    public GuardarServicioDto ADto() => new(Nombre, Descripcion, PrecioBase, GarantiaDias, Activo);
}

public sealed class ServicioIndexViewModel
{
    [StringLength(100)]
    public string? Termino { get; set; }
    public int Pagina { get; set; } = 1;
    public PagedResult<ServicioDto> Resultado { get; set; } = new();
    public int TotalPaginas => Math.Max(1, (Resultado.TotalCount + 24) / 25);
}
