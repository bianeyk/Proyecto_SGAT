using System.ComponentModel.DataAnnotations;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Tecnico;

namespace SGAT.Web.ViewModels.OrdenServicio;

public sealed class OrdenServicioViewModel
{
    public int IdOrdenServicio { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un equipo.")]
    [Display(Name = "Equipo")]
    public int IdEquipo { get; set; }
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
}

public sealed class EstadoOrdenViewModel
{
    [Range(1, int.MaxValue)]
    public int IdEstadoServicio { get; set; }
    [Required, StringLength(24)]
    public string Version { get; set; } = "";
    [StringLength(1000)]
    public string? Comentario { get; set; }
    [StringLength(500)]
    public string? MotivoSinCobro { get; set; }
}

public sealed class GarantiaOrdenViewModel
{
    [Range(1, 3650)]
    public int? Dias { get; set; }
    [Required, StringLength(24)]
    public string Version { get; set; } = "";
    public List<PlazoRepuestoViewModel> Repuestos { get; set; } = [];

    public DefinirGarantiaOrdenDto ADto() => new(Dias, Repuestos.Select(r => new PlazoRepuestoDto(r.IdRepuesto, r.Dias)).ToList(), Version);
}

public sealed class PlazoRepuestoViewModel
{
    public int IdRepuesto { get; set; }
    [Range(1, 3650)]
    public int Dias { get; set; }
}
