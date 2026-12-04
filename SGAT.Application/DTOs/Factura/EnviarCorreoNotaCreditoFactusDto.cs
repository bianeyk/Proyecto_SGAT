using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SGAT.Application.DTOs.Factura;

public sealed record EnviarCorreoNotaCreditoFactusDto(
    [Required, EmailAddress] string Email,
    [property: JsonPropertyName("pdf_base_64_encoded")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? PdfBase64Encoded);
