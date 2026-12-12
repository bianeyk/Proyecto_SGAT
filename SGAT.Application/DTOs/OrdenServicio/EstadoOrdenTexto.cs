using SGAT.Domain.Enums;

namespace SGAT.Application.DTOs.OrdenServicio;

public static class EstadoOrdenTexto
{
    public static string Texto(this EstadoOrden progreso) => progreso switch
    {
        EstadoOrden.PendienteRevision => "Pendiente de revisión",
        EstadoOrden.EnDiagnostico => "En diagnóstico",
        EstadoOrden.EsperandoRepuestos => "Esperando repuestos",
        EstadoOrden.EnReparacion => "En reparación",
        EstadoOrden.Finalizado => "Finalizado",
        EstadoOrden.NoReparable => "No reparable",
        _ => progreso.ToString()
    };
}
