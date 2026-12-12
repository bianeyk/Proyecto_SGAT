using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;
using SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// Cada dato tiene su responsabilidad:
// - OrdenServicio.IdEstadoServicio: en qué quedó esta atención.
// - OrdenServicio.EstadoOrden: progreso y resultado técnico de esta orden.
// - Equipo.IdEstadoServicio: situación actual del equipo.
internal static class EstadoAtencion
{
    public static void Aplicar(OrdenServicio orden, int idEstado, bool esVigente)
    {
        orden.IdEstadoServicio = idEstado;
        orden.EstadoOrden = ProgresoTecnico(idEstado) ?? orden.EstadoOrden;

        // Una atención anterior no cambia la situación actual del equipo.
        if (esVigente && orden.Equipo is not null)
            orden.Equipo.IdEstadoServicio = idEstado;
    }

    // Entregar o cancelar no es un avance técnico: se conserva el resultado que ya tenía.
    private static EstadoOrden? ProgresoTecnico(int idEstado) => idEstado switch
    {
        EstadosServicioSistema.Recibido => EstadoOrden.PendienteRevision,
        EstadosServicioSistema.Diagnostico => EstadoOrden.EnDiagnostico,
        EstadosServicioSistema.Bodega => EstadoOrden.EsperandoRepuestos,
        EstadosServicioSistema.EnReparacion => EstadoOrden.EnReparacion,
        EstadosServicioSistema.Listo => EstadoOrden.Finalizado,
        _ => null
    };
}
