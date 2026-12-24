using System.ComponentModel.DataAnnotations;

namespace SGAT.Application.DTOs.Cliente
{
    public class CrearClienteDto
    {
        [Required(ErrorMessage = "El número de documento es obligatorio.")]
        [StringLength(15, ErrorMessage = "El documento no puede superar los 15 caracteres.")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "El documento solo debe contener números.")]
        public string NumDocumento { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(250, ErrorMessage = "El nombre no puede superar los 250 caracteres.")]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s\-'\.]+$", ErrorMessage = "El nombre contiene caracteres no permitidos.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "El teléfono solo debe contener números.")]
        public string Telefono { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
        [StringLength(150, ErrorMessage = "El correo no puede superar los 150 caracteres.")]
        public string? Email { get; set; }

        [StringLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
        [RegularExpression(@"^[a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s#.,\/-]+$", ErrorMessage = "La dirección contiene caracteres no permitidos.")]
        public string? Direccion { get; set; }

        public bool EsColaborador { get; set; } = false;

        public bool Activo { get; set; } = true;
    }
}
