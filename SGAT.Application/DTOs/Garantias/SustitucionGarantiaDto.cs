namespace SGAT.Application.DTOs.Garantias;

// Qué unidad recibió el cliente a cambio de la defectuosa, y en qué solicitud.
public sealed record SustitucionGarantiaDto
{
    public int IdGarantiaOriginal { get; init; }
    public int IdGarantiaNueva { get; init; }
    public int IdSolicitud { get; init; }
    public string Codigo { get; init; } = "";
    public int? IdUnidadOriginal { get; init; }
    public int? IdUnidadNueva { get; init; }
    public string? SerialNueva { get; init; }
    // La original ya pasó al negocio por este reemplazo. Si luego se repara y se vende, es de otro cliente.
    public bool Recibida { get; init; }

    // Motivo con el que queda el movimiento de la unidad. Termina en el código de la solicitud.
    public const string MotivoRecepcion = "El cliente la entrega por el reemplazo de la garantía ";
}
