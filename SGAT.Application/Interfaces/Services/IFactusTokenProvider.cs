namespace SGAT.Application.Interfaces.Services;

public interface IFactusTokenProvider
{
    Task<string> ObtenerAccessTokenAsync(CancellationToken cancellationToken);
}
