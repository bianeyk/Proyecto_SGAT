using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Interfaces.Services;

public enum AccionInventarioGarantia
{
    BloquearDefecto, IniciarRevision, RecuperarUnidad, DarDeBaja,
    DespacharProveedor, RecibirProveedor, RegistrarDestino, EntregarReemplazo
}

public sealed record TransicionInventarioGarantia(
    int IdLote, AccionInventarioGarantia Accion, Guid Operacion, int Linea,
    string Actor, string Motivo, int? IdReclamo = null, int? IdOrden = null,
    DestinoFisicoGarantiaProveedorEnum? Destino = null);

// El escritor compartido valida y conserva propiedad, custodia, saldos y movimientos en la transacción activa.
// Debe deduplicar operación/línea y validar la procedencia comercial antes de reincorporar una devolución.
public interface IEscritorInventarioGarantias
{
    Task AplicarAsync(TransicionInventarioGarantia transicion, CancellationToken cancellationToken);
}

public interface ISerialInternoGarantias
{
    Task<string> GenerarAsync(CancellationToken cancellationToken);
    // Reserva todos de una vez, para no hacer una consulta por unidad con los bloqueos tomados.
    Task<IReadOnlyList<string>> GenerarVariosAsync(int cantidad, CancellationToken cancellationToken);
}
