using System.Text.Json;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services;

// Copia completa del diagnóstico y del resultado de una orden antes de un cambio.
internal sealed record FotoDiagnostico(
    string TecnicoId, string? FallaReportada, string DiagnosticoDetallado,
    string? Causa, string? Recomendacion, string? SolucionAplicada,
    bool RequiereRepuestos, string? RepuestosSugeridos, decimal CostoManoDeObra, decimal CostoTotalEstimado,
    DateTime FechaInicio, DateTime? FechaFinalizacion, string Avance, DateTime? FechaCierre, decimal CostoTotal,
    string? IdAutor = null, DateTime? FechaVersion = null)
{
    // El autor de la versión puede ser un técnico anterior, si la orden se reasignó.
    public static FotoDiagnostico De(OrdenServicio orden, AutoriaDiagnosticoDto? autoria = null)
    {
        var d = orden.DiagnosticoTecnico!;
        return new(d.TecnicoId, d.FallaReportada, d.DiagnosticoDetallado, d.Causa, d.Recomendacion, d.SolucionAplicada,
            d.RequiereRepuestos, d.RepuestosSugeridos, d.CostoManoDeObra, d.CostoTotalEstimado,
            d.FechaInicio, d.FechaFinalizacion, orden.EstadoOrden.ToString(), orden.FechaCierre, orden.CostoTotal,
            autoria?.IdUsuario, autoria?.Fecha);
    }
}

// Registros del Taller en la bitácora común. Se crean antes de modificar la orden.
internal static class RegistroTaller
{
    public const string Modulo = "Taller";
    public const string Tabla = "OrdenesServicio";

    public static string Bloqueo(int idOrden) => $"taller:orden:{idOrden}";
    public const string NuevaVersion = "Versión de diagnóstico";
    public const string PlazoGeneral = "Garantía general";
    public const string PlazoRepuestos = "Garantía de repuestos";
    public const string EntregaSinCobro = "Entrega sin cobro";
    public const string Reevaluacion = "Reevaluación";
    public const string CostoReevaluado = "Costo tras la reevaluación";

    public static string? Detalle(string? valoresNuevos)
    {
        using var datos = JsonDocument.Parse(valoresNuevos ?? "{}");
        return datos.RootElement.TryGetProperty("Detalle", out var detalle) ? detalle.GetString() : null;
    }

    public static Auditoria Crear(
        OrdenServicio orden, string evento, string detalle, string usuario, DateTime fecha,
        AutoriaDiagnosticoDto? autoria = null) => new()
    {
        Tabla = Tabla, RegistroId = orden.IdOrdenServicio, IdUsuario = usuario, Modulo = Modulo,
        Accion = AccionAuditoriaEnum.UPDATE, Observacion = evento, CreatedAt = fecha,
        ValoresAnteriores = JsonSerializer.Serialize(FotoDiagnostico.De(orden, autoria)),
        ValoresNuevos = JsonSerializer.Serialize(new { Evento = evento, Detalle = detalle })
    };
}
