using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SGAT.Application.DTOs.Factura;

public sealed record RenovarTokenFactusDto(
    [Required] [property: JsonPropertyName("refresh_token")] string RefreshToken);
