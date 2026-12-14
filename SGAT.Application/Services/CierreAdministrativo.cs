using SGAT.Application.DTOs;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// El cierre administrativo confirma que no queda nada por resolver y libera el equipo.
internal static class CierreAdministrativo
{
    public static IReadOnlyList<string> Pendientes(
        bool entregada, bool cancelada, EstadoOrden progreso, decimal costo, DatosCierreOrdenDto datos)
    {
        var pendientes = new List<string>();
        if (!entregada) pendientes.Add("Falta registrar la entrega del equipo.");
        if (!cancelada && !EstadoAtencion.TieneResultado(progreso)) pendientes.Add("Falta el resultado técnico.");
        if (datos.TieneReservas) pendientes.Add("Hay productos reservados sin entregar ni liberar.");
        // Cancelada o cubierta por garantía, solo cuenta lo que sí se facturó. Un crédito autorizado sigue vigente en Cartera.
        var saldo = datos.Saldo(cancelada ? 0 : costo);
        if (saldo > 0 && !datos.ConCredito)
            pendientes.Add($"Hay un saldo pendiente de {saldo.Pesos()}. Registra el pago o autoriza el crédito.");
        return pendientes;
    }
}
