using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.OrdenServicio;

namespace SGAT.Web.ViewModels.OrdenServicio;

public sealed class OrdenServicioViewModel
{
    public int IdOrdenServicio { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un equipo.")]
    [Display(Name = "Equipo")]
    public int IdEquipo { get; set; }
    [Required(ErrorMessage = "Debes seleccionar un estado.")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un estado válido.")]
    [Display(Name = "Estado del servicio")]
    public int? IdEstadoServicio { get; set; }
    [Required, RegularExpression("^(BAJA|MEDIA|ALTA)$")]
    public string Prioridad { get; set; } = "MEDIA";
    [DataType(DataType.Date), Display(Name = "Fecha prometida")]
    public DateTime? FechaPrometida { get; set; }
    [StringLength(2000), Display(Name = "Falla reportada")]
    public string? Diagnostico { get; set; }
    [StringLength(2000)]
    public string? Observaciones { get; set; }
    [StringLength(24)]
    public string Version { get; set; } = "";
    public IReadOnlyList<OpcionOrdenDto> Equipos { get; set; } = [];
    public IReadOnlyList<OpcionOrdenDto> Estados { get; set; } = [];
}

public sealed class EstadoOrdenViewModel
{
    [Range(1, int.MaxValue)]
    public int IdEstadoServicio { get; set; }
    [Required, StringLength(24)]
    public string Version { get; set; } = "";
    [StringLength(1000)]
    public string? Comentario { get; set; }
}
