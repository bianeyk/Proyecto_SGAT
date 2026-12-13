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
        AgregarPendientesDeCobro(pendientes, cancelada, costo, datos);
        return pendientes;
    }

    // Sin costo no se exige factura. Cancelada o cubierta por garantía, solo cuenta lo que sí se facturó.
    private static void AgregarPendientesDeCobro(
        List<string> pendientes, bool cancelada, decimal costo, DatosCierreOrdenDto datos)
    {
        if (costo > 0 && !cancelada && !datos.CubiertaPorGarantia && datos.Facturas.Count == 0)
            pendientes.Add("La orden tiene costo y falta su factura.");
        // Cartera no guarda todavía la autorización de un crédito, así que una deuda impide el cierre.
        foreach (var factura in datos.Facturas.Where(f => !f.Pagada))
            pendientes.Add($"La factura {factura.Numero} tiene un saldo pendiente de $ {factura.Saldo.Cifra()}.");
    }
}
