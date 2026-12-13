using System.Text.Json;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// Copia completa del diagnóstico y del resultado de una orden antes de un cambio.
internal sealed record FotoDiagnostico(
    string TecnicoId, string? FallaReportada, string DiagnosticoDetallado, string? SolucionAplicada,
    bool RequiereRepuestos, string? RepuestosSugeridos, decimal CostoManoDeObra, decimal CostoTotalEstimado,
    DateTime FechaInicio, DateTime? FechaFinalizacion, string Avance, DateTime? FechaCierre, decimal CostoTotal)
{
    public static FotoDiagnostico De(OrdenServicio orden)
    {
        var d = orden.DiagnosticoTecnico!;
        return new(d.TecnicoId, d.FallaReportada, d.DiagnosticoDetallado, d.SolucionAplicada,
            d.RequiereRepuestos, d.RepuestosSugeridos, d.CostoManoDeObra, d.CostoTotalEstimado,
            d.FechaInicio, d.FechaFinalizacion, orden.EstadoOrden.ToString(), orden.FechaCierre, orden.CostoTotal);
    }
}

// Registros del Taller en la bitácora común. Se crean antes de modificar la orden.
internal static class RegistroTaller
{
    public const string Modulo = "Taller";
    public const string Tabla = "OrdenesServicio";

    public static string Bloqueo(int idOrden) => $"taller:orden:{idOrden}";

    public static Auditoria Crear(
        OrdenServicio orden, string evento, string detalle, string usuario, DateTime fecha) => new()
    {
        Tabla = Tabla, RegistroId = orden.IdOrdenServicio, IdUsuario = usuario, Modulo = Modulo,
        Accion = AccionAuditoriaEnum.UPDATE, Observacion = evento, CreatedAt = fecha,
        ValoresAnteriores = JsonSerializer.Serialize(FotoDiagnostico.De(orden)),
        ValoresNuevos = JsonSerializer.Serialize(new { Evento = evento, Detalle = detalle })
    };
}
