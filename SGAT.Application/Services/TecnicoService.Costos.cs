using SGAT.Application.DTOs;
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
        if (dto.Version is null || dto.CostoAnterior != anterior)
            throw new InvalidOperationException(
                "La orden se reevaluó y conserva un costo. Recarga la página para revisarlo antes de guardar.");
        var cambia = dto.CostoFinal != anterior;
        if (cambia && await TieneCobrosAsync(orden, cancellationToken))
            throw new InvalidOperationException(
                "La orden tiene una factura vigente, pagos o un crédito. Solo puedes confirmar el costo anterior.");
        if (!cambia && !dto.CostoConfirmado)
            throw new InvalidOperationException("Confirma el costo anterior o escribe el nuevo valor.");

        var detalle = cambia
            ? $"Costo total cambiado de {anterior.Cifra()} a {dto.CostoFinal.Cifra()}."
            : $"Costo total confirmado en {anterior.Cifra()}.";
        _tecnicoRepo.AddAuditoria(RegistroTaller.Crear(
            orden, RegistroTaller.CostoReevaluado, detalle, actorId, fecha));
        return cambia ? $" Antes de la reevaluación: {anterior.Cifra()}." : " Confirmado tras la reevaluación.";
    }

    // Dentro de la transacción Serializable: una factura o un pago vinculado a la vez espera a que esto termine.
    // Solo se ven los que guardan su orden. La pantalla de facturas todavía no lo hace.
    private async Task<bool> TieneCobrosAsync(OrdenServicio orden, CancellationToken cancellationToken) =>
        (await _tecnicoRepo.ConsultarIntervencionAsync(orden.IdOrdenServicio, NotaInicial, cancellationToken)).TieneCobros;

    // La solución completa queda en el diagnóstico. Aquí se recorta ella y nunca el costo.
    private static string NotaConCosto(string nota, decimal costo, string cambioCosto)
    {
        const string corte = "... (texto completo en la ficha técnica)";
        var importe = CostoEnHistorial.Agregar("", costo) + cambioCosto;
        var espacio = LongitudMaximaNota - importe.Length;
        return (nota.Length <= espacio ? nota : nota[..(espacio - corte.Length)] + corte) + importe;
    }

    private static void ExigirImporte(decimal valor)
    {
        if (!ImporteAttribute.EsImporte(valor)) throw new InvalidOperationException(ImporteAttribute.Mensaje);
    }

    private async Task<IReadOnlyList<CambioCostoDto>> ObtenerCostosReevaluadosAsync(
        int ordenId, CancellationToken cancellationToken) =>
        (await _tecnicoRepo.ConsultarRegistrosAsync(ordenId, RegistroTaller.CostoReevaluado, cancellationToken))
            .Select(r => new CambioCostoDto(RegistroTaller.Detalle(r.Nuevo), r.Usuario, r.Fecha)).ToList();
}
