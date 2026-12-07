namespace SGAT.Infrastructure.Services;

public sealed class FactusTokenCache
{
    private readonly SemaphoreSlim _renovacion = new(1, 1);
    private readonly object _sync = new();
    private string? _accessToken;
    private string? _refreshToken;
    private DateTimeOffset _expiraEn;

    public SemaphoreSlim Renovacion => _renovacion;

    public (string? AccessToken, string? RefreshToken, DateTimeOffset ExpiraEn) Leer()
    {
        lock (_sync)
            return (_accessToken, _refreshToken, _expiraEn);
    }

    public void Guardar(string accessToken, string refreshToken, int expiresIn)
    {
        lock (_sync)
        {
            _accessToken = accessToken;
            _refreshToken = refreshToken;
            _expiraEn = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
        }
    }

    public void InvalidarAccessToken()
    {
        lock (_sync)
            _expiraEn = DateTimeOffset.MinValue;
    }
}
