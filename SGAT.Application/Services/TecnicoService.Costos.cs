using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;

namespace SGAT.Application.Services;

public partial class TecnicoService
{
    // Reevaluada, sin cancelar y todavía sin un resultado nuevo.
    private async Task<bool> EstaEnReevaluacionAsync(OrdenServicio orden, CancellationToken cancellationToken) =>
        !EstadoAtencion.TieneResultado(orden.EstadoOrden)
        && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado
        && await _tecnicoRepo.TieneRegistroAsync(
            orden.IdOrdenServicio, RegistroTaller.Reevaluacion, cancellationToken);

    // Se llama antes de guardar el nuevo resultado. Devuelve el texto que acompaña al costo en el historial.
    private async Task<string> ConfirmarCostoAsync(
        OrdenServicio orden, FinalizarReparacionDto dto, string actorId, DateTime fecha, CancellationToken cancellationToken)
    {
        if (!await EstaEnReevaluacionAsync(orden, cancellationToken)) return "";
        var anterior = orden.CostoTotal;
        if (dto.CostoAnterior != anterior)
            throw new InvalidOperationException(
                "La orden se reevaluó y conserva un costo. Recarga la página para revisarlo antes de guardar.");
        var cambia = dto.CostoFinal != anterior;
        if (!cambia && !dto.CostoConfirmado)
            throw new InvalidOperationException("Confirma el costo anterior o escribe el nuevo valor.");

        var detalle = cambia
            ? $"Costo total cambiado de {anterior:N2} a {dto.CostoFinal:N2}."
            : $"Costo total confirmado en {anterior:N2}.";
        _tecnicoRepo.AddAuditoria(RegistroTaller.Crear(
            orden, RegistroTaller.CostoReevaluado, detalle, actorId, fecha));
        return cambia ? $" Antes de la reevaluación: {anterior:N2}." : " Confirmado tras la reevaluación.";
    }
}
