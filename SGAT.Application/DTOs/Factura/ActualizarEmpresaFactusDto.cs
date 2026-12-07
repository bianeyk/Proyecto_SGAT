using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SGAT.Application.DTOs.Factura;

public sealed class ActualizarEmpresaFactusDto
{
    [Required]
    [JsonPropertyName("legal_organization_code")]
    public string CodigoOrganizacionLegal { get; init; } = "";

    [JsonPropertyName("company")]
    public string? Empresa { get; init; }

    [JsonPropertyName("trade_name")]
    public string? NombreComercial { get; init; }

    [JsonPropertyName("names")]
    public string? Nombres { get; init; }

    [JsonPropertyName("surnames")]
    public string? Apellidos { get; init; }

    [JsonPropertyName("registration_code")]
    public string? CodigoRegistro { get; init; }

    [JsonPropertyName("economic_activity")]
    public string? ActividadEconomica { get; init; }

    [JsonPropertyName("phone")]
    public string? Telefono { get; init; }

    [EmailAddress]
    [JsonPropertyName("email")]
    public string? Correo { get; init; }

    [JsonPropertyName("address")]
    public string? Direccion { get; init; }

    [JsonPropertyName("tribute_code")]
    public string? CodigoTributo { get; init; }

    [Required]
    [JsonPropertyName("municipality_code")]
    public string CodigoMunicipio { get; init; } = "";

    [JsonPropertyName("responsibilities")]
    public string? Responsabilidades { get; init; }
}
