using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Empresa;

public sealed class GuardarEmpresaDto
{
    [Required, StringLength(150)]
    public string Nombre { get; set; } = "";

    [Required, StringLength(50)]
    public string Nit { get; set; } = "";

    [StringLength(255)]
    public string? Direccion { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    public string? Politicas { get; set; }
}
