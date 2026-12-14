using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

public partial class TecnicoService
{
    private const string OrdenCambio = "La orden cambió. Recarga la página antes de continuar.";

    // La orden vuelve a la cola. Solo si el técnico la tomó y todavía no hizo nada con ella.
    public Task LiberarOrdenAsync(
        CambioResponsableDto dto, string actorId, CancellationToken cancellationToken = default) => EnTransaccionAsync(dto.OrdenId, async () =>
    {
        var orden = await ObtenerPropiaAsync(dto, actorId, cancellationToken);
        var intervencion = await _tecnicoRepo.ConsultarIntervencionAsync(
            orden.IdOrdenServicio, NotaInicial, cancellationToken);
        if (ImpedimentoLiberar(orden, intervencion) is { } impedimento)
            throw new InvalidOperationException(impedimento);

        var ahora = await _fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        const string detalle = "Orden liberada por su técnico, sin intervención. Queda disponible en el Taller.";
        var registro = RegistroTaller.Crear(orden, "Liberación", detalle, actorId, ahora);
        _tecnicoRepo.RemoveDiagnostico(orden.DiagnosticoTecnico!);
        await AplicarProgresoAsync(orden, EstadoOrden.PendienteRevision, cancellationToken);
        await GuardarCambioAsync(orden, registro, detalle, cancellationToken);
    });

    // El bloqueo lo comparte Garantías, para que no resuelva la reclamación vinculada en el mismo momento.
    // Los repuestos usan ReadCommitted: los protegen los bloqueos de la orden y del producto,
    // y así dos órdenes distintas no se estorban al reservar.
    private async Task EnTransaccionAsync(
        int ordenId, Func<Task> accion, IsolationLevel aislamiento = IsolationLevel.Serializable)
    {
        try
        {
            await using var transaccion = await _transacciones.BeginTransactionAsync(aislamiento);
            await BloquearOrdenAsync(ordenId);
            await accion();
            await transaccion.CommitAsync();
        }
        // EF envuelve un interbloqueo en InvalidOperationException. Las reglas del Taller no llevan causa interna.
        catch (Exception ex) when (ex is DbUpdateConcurrencyException or InvalidOperationException { InnerException: not null })
        {
            _logger.LogWarning(ex, "Conflicto de concurrencia en la orden {OrdenId} del Taller.", ordenId);
            throw new InvalidOperationException(OrdenCambio);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "No se pudo guardar el cambio de la orden {OrdenId} en el Taller.", ordenId);
            throw new InvalidOperationException("No se pudo guardar el cambio. Inténtalo más tarde o avisa al Administrador.");
        }
    }

    private async Task BloquearOrdenAsync(int ordenId)
    {
        try
        {
            await _bloqueos.AcquireLockAsync(RegistroTaller.Bloqueo(ordenId));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "No se pudo bloquear la orden {OrdenId} del Taller.", ordenId);
            throw new InvalidOperationException("Otra persona está cambiando la orden. Inténtalo de nuevo.");
        }
    }

    private async Task<OrdenServicio> ObtenerPropiaAsync(
        CambioResponsableDto dto, string actorId, CancellationToken cancellationToken)
    {
        var orden = await ObtenerResponsableAsync(dto.OrdenId, actorId, cancellationToken);
        ExigirVersion(orden, dto.Version);
        return orden;
    }

    private async Task<OrdenServicio> ObtenerResponsableAsync(
        int ordenId, string actorId, CancellationToken cancellationToken)
    {
        var orden = await _tecnicoRepo.GetOrdenParaActualizacionAsync(ordenId, cancellationToken);
        return orden is not null && !string.IsNullOrWhiteSpace(actorId) && EsResponsable(orden, actorId)
            ? orden
            : throw new KeyNotFoundException("La orden no está disponible.");
    }

    private static void ExigirVersion(OrdenServicio orden, string version)
    {
        if (version != Convert.ToBase64String(orden.Version))
            throw new InvalidOperationException(OrdenCambio);
    }

    private static string? ImpedimentoLiberar(OrdenServicio orden, IntervencionOrdenDto intervencion)
    {
        if (EsGarantia(orden) || !EsOrdenEditable(orden) || orden.EstadoOrden != EstadoOrden.EnDiagnostico
            || orden.IdEstadoServicio != EstadosServicioSistema.Diagnostico)
            return "Solo puedes liberar una orden que tomaste y sigue en diagnóstico.";
        if (!EsDiagnosticoVacio(orden.DiagnosticoTecnico) || intervencion.TieneNotas)
            return "La orden ya tiene intervención técnica. El Gerente puede reasignarla.";
        if (intervencion.FueReasignada)
            return "El Gerente te asignó esta orden. Pídele que la reasigne.";
        if (intervencion.TieneRepuestos || intervencion.TieneServicios)
            return "La orden tiene repuestos o servicios asociados. No se puede liberar.";
        return intervencion.TieneCobros || intervencion.TieneGarantiaAbierta
            ? "La orden tiene facturas, pagos o una garantía pendiente. No se puede liberar."
            : null;
    }

    // El diagnóstico automático que se crea al tomar la orden, sin ningún dato del técnico.
    private static bool EsDiagnosticoVacio(DiagnosticoTecnico? diagnostico) => diagnostico is
    {
        DiagnosticoDetallado: DiagnosticoInicial,
        Causa: null,
        Recomendacion: null,
        SolucionAplicada: null,
        RequiereRepuestos: false,
        RepuestosSugeridos: null,
        CostoManoDeObra: 0,
        CostoTotalEstimado: 0,
        FechaFinalizacion: null
    };

    // El cambio, su historial y su registro en Auditorias se guardan juntos o no se guardan.
    private async Task GuardarCambioAsync(
        OrdenServicio orden, Auditoria registro, string detalle, CancellationToken cancellationToken)
    {
        _tecnicoRepo.AddAuditoria(registro);
        _tecnicoRepo.UpdateOrden(orden);
        await _tecnicoRepo.AddHistorialAsync(new HistorialServicio
        {
            IdOrdenServicio = orden.IdOrdenServicio,
            IdEstadoServicio = orden.IdEstadoServicio,
            EstadoOrden = orden.EstadoOrden,
            IdUsuario = registro.IdUsuario,
            Comentario = detalle,
            CreatedAt = registro.CreatedAt
        }, cancellationToken);
        await _tecnicoRepo.SaveChangesAsync(cancellationToken);
    }
}
