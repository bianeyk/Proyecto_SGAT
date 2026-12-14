using SGAT.Application.DTOs.Inventario;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

// Qué se puede hacer con una unidad. Lo usan el servicio, que decide, y la pantalla, que ofrece los botones.
public static class AccionesUnidad
{
    // El Gerente reporta defectos y solicita la baja. Darla de baja o ajustar el inventario es del Administrador.
    public static bool SoloAdministrador(AccionUnidad accion) =>
        accion is AccionUnidad.DarDeBaja or AccionUnidad.AjustarSalida or AccionUnidad.Reincorporar;

    public static IReadOnlyList<AccionUnidad> Permitidas(UnidadInventarioDetalleDto unidad)
    {
        if (!unidad.EsIndividualizado || unidad.Propiedad != PropiedadLoteProductoEnum.DEL_LOCAL) return [];
        IReadOnlyList<AccionUnidad> acciones = unidad.Estado switch
        {
            EstadoLoteProductoEnum.DISPONIBLE => [AccionUnidad.ReportarDefecto, AccionUnidad.AjustarSalida],
            // La confirma el Administrador en el reclamo, al registrar el destino.
            EstadoLoteProductoEnum.EN_GARANTIA_PROVEEDOR when unidad.RetenidaPorProveedor && unidad.BajaSolicitada is null => [AccionUnidad.SolicitarBaja],
            EstadoLoteProductoEnum.DEFECTUOSO => [AccionUnidad.IniciarRevision, AccionUnidad.DarDeBaja],
            EstadoLoteProductoEnum.EN_REVISION => [AccionUnidad.Recuperar, AccionUnidad.DarDeBaja],
            // La que se quedó el proveedor no está para volver.
            EstadoLoteProductoEnum.BAJA when !unidad.CompraAnulada && unidad.Custodia == CustodiaLoteProductoEnum.FUERA_DE_CUSTODIA => [AccionUnidad.Reincorporar],
            _ => []
        };
        if (unidad.BajaSolicitada is null && acciones.Contains(AccionUnidad.DarDeBaja))
            acciones = [.. acciones, AccionUnidad.SolicitarBaja];
        // Con un reclamo abierto al proveedor, el destino de la unidad lo decide el reclamo.
        return unidad.ReclamoAbierto
            ? acciones.Where(a => a is AccionUnidad.ReportarDefecto or AccionUnidad.IniciarRevision
                || (a == AccionUnidad.SolicitarBaja && unidad.RetenidaPorProveedor)).ToList()
            : acciones;
    }

    internal static OperacionInventario Operacion(AccionUnidad accion) => accion switch
    {
        AccionUnidad.ReportarDefecto => OperacionInventario.BloquearDisponible,
        AccionUnidad.IniciarRevision => OperacionInventario.IniciarRevision,
        AccionUnidad.Recuperar => OperacionInventario.Recuperar,
        AccionUnidad.DarDeBaja => OperacionInventario.DarDeBaja,
        AccionUnidad.AjustarSalida => OperacionInventario.AjustarSalida,
        AccionUnidad.Reincorporar => OperacionInventario.Reincorporar,
        _ => throw new ArgumentException("Selecciona una acción válida.")
    };
}
