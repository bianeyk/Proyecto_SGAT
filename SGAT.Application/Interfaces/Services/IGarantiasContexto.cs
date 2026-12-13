namespace SGAT.Application.Interfaces.Services;

public interface IGarantiasContexto
{
    string? IdGestor { get; }

    // Usuario con rol Técnico. Solo registra el diagnóstico y el resultado de sus garantías asignadas.
    string? IdTecnico { get; }
}
