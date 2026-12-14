using System.Text.Json;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;

namespace SGAT.Application.Services;

public partial class TecnicoService
{
    private static string? Opcional(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static bool ModificaDiagnostico(OrdenServicio orden, RegistrarDiagnosticoDto dto)
    {
        var d = orden.DiagnosticoTecnico!;
        return d.DiagnosticoDetallado != dto.DiagnosticoDetallado
            || Opcional(d.Causa) != Opcional(dto.Causa)
            || Opcional(d.Recomendacion) != Opcional(dto.Recomendacion)
            || d.RequiereRepuestos != dto.RequiereRepuestos
            || Opcional(d.RepuestosSugeridos) != Opcional(dto.RepuestosSugeridos)
            || (!EsGarantia(orden) && d.CostoManoDeObra != dto.CostoManoDeObra);
    }

    // Se llama antes de modificar. Queda en el mismo guardado que el cambio: se confirman juntos o ninguno.
    private async Task ConservarVersionAsync(
        OrdenServicio orden, string actorId, DateTime fecha, CancellationToken cancellationToken)
    {
        var autoria = await ObtenerAutoriaAsync(orden, cancellationToken);
        _tecnicoRepo.AddAuditoria(RegistroTaller.Crear(orden, RegistroTaller.NuevaVersion,
            "Se conserva la versión anterior del diagnóstico.", actorId, fecha, autoria));
    }

    private async Task<AutoriaDiagnosticoDto> ObtenerAutoriaAsync(
        OrdenServicio orden, CancellationToken cancellationToken) =>
        await _tecnicoRepo.ObtenerAutoriaDiagnosticoAsync(
            orden.IdOrdenServicio, RegistroTaller.NuevaVersion, NotaInicial, NotaDiagnostico, cancellationToken)
        ?? new(orden.DiagnosticoTecnico!.TecnicoId, orden.DiagnosticoTecnico.FechaInicio);

    private async Task<IReadOnlyList<VersionDiagnosticoDto>> ObtenerVersionesAsync(
        OrdenServicio orden, CancellationToken cancellationToken)
    {
        var registros = await _tecnicoRepo.ConsultarRegistrosAsync(
            orden.IdOrdenServicio, RegistroTaller.NuevaVersion, cancellationToken);
        var fotos = registros
            .Select(r => (Registro: r, Foto: JsonSerializer.Deserialize<FotoDiagnostico>(r.Anterior!)!))
            .Where(x => !SinHallazgos(x.Foto)).ToList();
        var nombres = await _tecnicoRepo.ObtenerNombresAsync(
            fotos.Select(x => x.Foto.IdAutor ?? x.Foto.TecnicoId).Distinct().ToList(), cancellationToken);
        return fotos.Select(x => MapearVersion(x.Registro, x.Foto, nombres) with
        {
            // Los costos de una garantía se consultan solo en su módulo.
            CostoManoDeObra = EsGarantia(orden) ? 0 : x.Foto.CostoManoDeObra
        }).ToList();
    }

    private static VersionDiagnosticoDto MapearVersion(
        RegistroTallerDto registro, FotoDiagnostico foto, IReadOnlyDictionary<string, string> nombres) => new()
    {
        Autor = nombres.GetValueOrDefault(foto.IdAutor ?? foto.TecnicoId, "Usuario no disponible"),
        Fecha = foto.FechaVersion ?? foto.FechaInicio,
        ReemplazadaPor = registro.Usuario,
        FechaReemplazo = registro.Fecha,
        DiagnosticoDetallado = foto.DiagnosticoDetallado,
        FallaReportada = foto.FallaReportada,
        Causa = foto.Causa,
        Recomendacion = foto.Recomendacion,
        RequiereRepuestos = foto.RequiereRepuestos,
        RepuestosSugeridos = foto.RepuestosSugeridos
    };

    // Solo el texto automático de cuando se tomó la orden, sin nada que haya escrito el técnico.
    private static bool SinHallazgos(FotoDiagnostico foto) => foto is
    {
        DiagnosticoDetallado: DiagnosticoInicial,
        Causa: null,
        Recomendacion: null,
        RequiereRepuestos: false,
        RepuestosSugeridos: null,
        CostoManoDeObra: 0
    };
}
