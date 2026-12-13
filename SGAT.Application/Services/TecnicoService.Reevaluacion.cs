using System.Text.Json;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public partial class TecnicoService
{
    private const int LongitudMaximaMotivo = 500;

    // Vuelve a diagnóstico una orden terminada. El resultado y el cierre anteriores quedan en Auditorias.
    public Task ReevaluarOrdenAsync(
        ReevaluarOrdenDto dto, string actorId, CancellationToken cancellationToken = default) => EnTransaccionAsync(dto.OrdenId, async () =>
    {
        var motivo = ValidarMotivo(dto.Motivo);
        var orden = await ObtenerPropiaAsync(new(dto.OrdenId, dto.Version), actorId, cancellationToken);
        var intervencion = await _tecnicoRepo.ConsultarIntervencionAsync(
            orden.IdOrdenServicio, NotaInicial, cancellationToken);
        if (ImpedimentoReevaluar(orden, intervencion) is { } impedimento)
            throw new InvalidOperationException(impedimento);

        var ahora = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        var detalle = DescribirReevaluacion(orden, motivo);
        var autoria = await ObtenerAutoriaAsync(orden, cancellationToken);
        var registro = RegistroTaller.Crear(orden, RegistroTaller.Reevaluacion, detalle, actorId, ahora, autoria);
        RetirarResultado(orden);
        await AplicarProgresoAsync(orden, EstadoOrden.EnDiagnostico, cancellationToken);
        await GuardarCambioAsync(orden, registro, detalle, cancellationToken);
    });

    private static string ValidarMotivo(string? texto)
    {
        var motivo = Opcional(texto) ?? throw new ArgumentException("Escribe el motivo de la reevaluación.");
        return motivo.Length <= LongitudMaximaMotivo
            ? motivo
            : throw new ArgumentException($"El motivo no puede superar {LongitudMaximaMotivo} caracteres.");
    }

    private static bool TerminadaSinEntregar(OrdenServicio orden) =>
        !EsGarantia(orden) && orden.Equipo is not null && EstadoAtencion.TieneResultado(orden.EstadoOrden)
        && !orden.FechaEntrega.HasValue && !orden.FechaCierreAdministrativo.HasValue
        && orden.IdEstadoServicio is EstadosServicioSistema.Listo or EstadosServicioSistema.Bodega;

    private static string? ImpedimentoReevaluar(OrdenServicio orden, IntervencionOrdenDto intervencion)
    {
        if (!TerminadaSinEntregar(orden))
            return "Solo se reevalúa una orden con resultado técnico, sin entregar ni cancelar.";
        // Falta el procedimiento administrativo de Facturación y Cartera para estos casos.
        if (intervencion.TieneCobros)
            return "La orden tiene una factura vigente o pagos. No se puede reevaluar desde el Taller.";
        // Reevaluar no puede invalidar lo que Garantías ya aprobó, rechazó o resolvió.
        return intervencion.TieneGarantiaDecidida
            ? "La garantía que atiende esta orden ya tiene una decisión. No se puede reevaluar desde el Taller."
            : null;
    }

    private static string DescribirReevaluacion(OrdenServicio orden, string motivo)
    {
        var cierre = orden.FechaCierre is { } fecha ? $", con cierre técnico del {fecha:dd/MM/yyyy HH:mm}" : "";
        var custodia = orden.IdEstadoServicio == EstadosServicioSistema.Bodega ? " El equipo sale de bodega." : "";
        return $"Reevaluación. Resultado anterior: {orden.EstadoOrden.Texto()}{cierre}.{custodia} Motivo: {motivo}";
    }

    // Deja la orden sin resultado. El diagnóstico y los costos se conservan: el total lo escribe el técnico
    // y puede incluir trabajo o repuestos reales. El nuevo resultado lo confirma o lo cambia.
    private static void RetirarResultado(OrdenServicio orden)
    {
        var diagnostico = orden.DiagnosticoTecnico!;
        diagnostico.SolucionAplicada = null;
        diagnostico.FechaFinalizacion = null;
        orden.FechaCierre = null;
    }

    private async Task<IReadOnlyList<ResultadoAnteriorDto>> ObtenerResultadosAsync(
        int ordenId, CancellationToken cancellationToken)
    {
        var registros = await _tecnicoRepo.ConsultarRegistrosAsync(
            ordenId, RegistroTaller.Reevaluacion, cancellationToken);
        // Solo el responsable reevalúa, y con resultado no hay reasignación: es quien terminó la orden.
        return registros.Select(r =>
        {
            var foto = JsonSerializer.Deserialize<FotoDiagnostico>(r.Anterior!)!;
            return new ResultadoAnteriorDto(Enum.Parse<EstadoOrden>(foto.Avance), r.Usuario, foto.SolucionAplicada,
                foto.DiagnosticoDetallado == DiagnosticoInicial ? "Sin hallazgos registrados." : foto.DiagnosticoDetallado,
                foto.FechaCierre, foto.CostoTotal, RegistroTaller.Detalle(r.Nuevo), r.Fecha);
        }).ToList();
    }
}
