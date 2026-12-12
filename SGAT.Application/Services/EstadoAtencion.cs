using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// Cada dato tiene su responsabilidad:
// - OrdenServicio.IdEstadoServicio: en qué quedó esta atención.
// - OrdenServicio.EstadoOrden: progreso y resultado técnico de esta orden.
// - Equipo.IdEstadoServicio: situación actual del equipo.
internal static class EstadoAtencion
{
    // Avance técnico: la orden y el equipo reflejan el estado que corresponde.
    public static void AplicarProgreso(OrdenServicio orden, EstadoOrden progreso, bool esVigente)
    {
        var idEstado = EstadoDelProgreso(progreso);
        orden.EstadoOrden = progreso;
        orden.IdEstadoServicio = idEstado;
        MoverEquipo(orden, idEstado, esVigente);
    }

    // Custodia, entrega o cancelación: conserva el resultado técnico que ya tenía la orden.
    public static void AplicarCustodia(OrdenServicio orden, int idEstado, bool esVigente)
    {
        // Guardar o devolver el equipo de una orden cancelada no la reabre.
        if (orden.IdEstadoServicio != EstadosServicioSistema.Cancelado)
            orden.IdEstadoServicio = idEstado;
        MoverEquipo(orden, idEstado, esVigente);
    }

    public static bool TieneResultado(EstadoOrden progreso) =>
        progreso is EstadoOrden.Finalizado or EstadoOrden.NoReparable;

    // Cambios de custodia, entrega y cancelación que puede hacer Administrador o Gerente.
    public static IReadOnlyList<int> DestinosCustodia(int idEstado, EstadoOrden progreso, int? idEstadoEquipo, bool entregada)
    {
        if (entregada || idEstado == EstadosServicioSistema.Entregado) return [];
        var cancelada = idEstado == EstadosServicioSistema.Cancelado;
        var enBodega = (cancelada ? idEstadoEquipo : idEstado) == EstadosServicioSistema.Bodega;
        var terminada = TieneResultado(progreso) && (enBodega || idEstado == EstadosServicioSistema.Listo);
        var destinos = new List<int>();
        if (!enBodega && (cancelada || terminada)) destinos.Add(EstadosServicioSistema.Bodega);
        if (cancelada || terminada) destinos.Add(EstadosServicioSistema.Entregado);
        if (!cancelada) destinos.Add(EstadosServicioSistema.Cancelado);
        return destinos;
    }

    // Esperar repuestos es un avance técnico: el equipo sigue en reparación.
    private static int EstadoDelProgreso(EstadoOrden progreso) => progreso switch
    {
        EstadoOrden.PendienteRevision => EstadosServicioSistema.Recibido,
        EstadoOrden.EnDiagnostico => EstadosServicioSistema.Diagnostico,
        EstadoOrden.EsperandoRepuestos or EstadoOrden.EnReparacion => EstadosServicioSistema.EnReparacion,
        EstadoOrden.Finalizado or EstadoOrden.NoReparable => EstadosServicioSistema.Listo,
        _ => throw new ArgumentOutOfRangeException(nameof(progreso))
    };

    // Solo la atención vigente cambia la situación actual del equipo.
    private static void MoverEquipo(OrdenServicio orden, int idEstado, bool esVigente)
    {
        if (esVigente && orden.Equipo is not null)
            orden.Equipo.IdEstadoServicio = idEstado;
    }
}
