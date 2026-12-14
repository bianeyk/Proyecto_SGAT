namespace SGAT.Application.DTOs.Tecnico;

// Quién escribió una versión del diagnóstico y cuándo.
public sealed record AutoriaDiagnosticoDto(string IdUsuario, DateTime Fecha);

// Registro del Taller tal como está en Auditorias.
public sealed record RegistroTallerDto(string Evento, string? Anterior, string? Nuevo, DateTime Fecha, string Usuario);

public sealed record VersionDiagnosticoDto
{
    public string Autor { get; init; } = "";
    public DateTime Fecha { get; init; }
    public string ReemplazadaPor { get; init; } = "";
    public DateTime FechaReemplazo { get; init; }
    public string DiagnosticoDetallado { get; init; } = "";
    public string? FallaReportada { get; init; }
    public string? Causa { get; init; }
    public string? Recomendacion { get; init; }
    public bool RequiereRepuestos { get; init; }
    public string? RepuestosSugeridos { get; init; }
    public decimal CostoManoDeObra { get; init; }
}
