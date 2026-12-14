namespace SGAT.Application.Interfaces.Services;

public interface IGarantiasContexto
{
    string? IdGestor { get; }

    // Autoriza la baja de una unidad recibida de un cliente.
    bool EsAdministrador { get; }

    // Usuario con rol Técnico. Solo registra el diagnóstico y el resultado de sus garantías asignadas.
    string? IdTecnico { get; }
}
