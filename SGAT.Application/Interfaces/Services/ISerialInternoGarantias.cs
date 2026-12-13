namespace SGAT.Application.Interfaces.Services;

public interface ISerialInternoGarantias
{
    Task<string> GenerarAsync(CancellationToken cancellationToken);
    // Reserva todos de una vez, para no hacer una consulta por unidad con los bloqueos tomados.
    Task<IReadOnlyList<string>> GenerarVariosAsync(int cantidad, CancellationToken cancellationToken);
}
