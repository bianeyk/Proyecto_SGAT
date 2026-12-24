using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Equipo;

public sealed class GuardarEquipoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un cliente válido.")]
    public int IdCliente { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría válida.")]
    public int IdCategoriaDispositivo { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una marca válida.")]
    public int IdMarca { get; set; }

    [Required(ErrorMessage = "El modelo es obligatorio.")]
    [StringLength(100, ErrorMessage = "El modelo no puede superar los 100 caracteres.")]
    public string Modelo { get; set; } = "";

    [StringLength(100, ErrorMessage = "El serial no puede superar los 100 caracteres.")]
    public string? Serial { get; set; }

    public bool SerialGenerado { get; set; }

    [StringLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
    public string? Descripcion { get; set; }

    [StringLength(24, ErrorMessage = "La versión de concurrencia no es válida.")]
    public string Version { get; set; } = "";
}
