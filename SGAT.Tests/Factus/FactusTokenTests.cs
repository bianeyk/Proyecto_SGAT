using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;
using SGAT.Infrastructure.DependencyInjection;
using SGAT.Infrastructure.Services;

namespace SGAT.Tests.Factus;

public sealed class FactusTokenTests
{
    private readonly FactusTokenCache _cache = new();
    private readonly Mock<IFactusAuthService> _auth = new(MockBehavior.Strict);

    private ServiceProvider CrearServicios()
    {
        var servicios = new ServiceCollection();
        servicios.AddInfrastructure(new ConfigurationBuilder().Build());
        servicios.AddSingleton(_cache);
        servicios.AddSingleton(_auth.Object);
        return servicios.BuildServiceProvider();
    }

    private RespuestaFactusDto Guardar()
    {
        _cache.Guardar("nuevo", "refresh-nuevo", 3600);
        return new(200, HttpSimulado.Elemento("""{"access_token":"nuevo"}"""));
    }

    [Fact]
    public async Task TokenVigenteNoAutentica()
    {
        _cache.Guardar("vigente", "refresh", 3600);
        using var servicios = CrearServicios();
        Assert.Equal("vigente", await servicios.GetRequiredService<IFactusTokenProvider>().ObtenerAccessTokenAsync(default));
        _auth.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(60)]
    public async Task TokenExpiradoOProximoARenovarUsaRefresh(int segundos)
    {
        _cache.Guardar("anterior", "refresh", segundos);
        _auth.Setup(a => a.RenovarTokenAsync(new RenovarTokenFactusDto("refresh"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guardar);
        using var servicios = CrearServicios();
        Assert.Equal("nuevo", await servicios.GetRequiredService<IFactusTokenProvider>().ObtenerAccessTokenAsync(default));
        _auth.Verify(a => a.ObtenerTokenAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshRechazadoUsaCredenciales()
    {
        _cache.Guardar("anterior", "refresh", 0);
        _auth.Setup(a => a.RenovarTokenAsync(It.IsAny<RenovarTokenFactusDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaFactusDto(401, default));
        _auth.Setup(a => a.ObtenerTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Guardar);
        using var servicios = CrearServicios();
        Assert.Equal("nuevo", await servicios.GetRequiredService<IFactusTokenProvider>().ObtenerAccessTokenAsync(default));
    }

    [Fact]
    public async Task SolicitudesConcurrentesCompartenUnaAutenticacion()
    {
        var entrada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continuar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _auth.Setup(a => a.ObtenerTokenAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            entrada.SetResult();
            await continuar.Task;
            return Guardar();
        });
        using var servicios = CrearServicios();
        var proveedor = servicios.GetRequiredService<IFactusTokenProvider>();
        var primera = proveedor.ObtenerAccessTokenAsync(default);
        await entrada.Task;
        var restantes = Enumerable.Range(0, 15).Select(_ => proveedor.ObtenerAccessTokenAsync(default)).ToArray();
        continuar.SetResult();
        Assert.All(await Task.WhenAll(restantes.Append(primera)), token => Assert.Equal("nuevo", token));
        _auth.Verify(a => a.ObtenerTokenAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(401, "{}")]
    [InlineData(200, "{}")]
    [InlineData(200, """{"access_token":"sin-cache"}""")]
    public async Task FalloLiberaSemaforo(int codigo, string json)
    {
        _auth.Setup(a => a.ObtenerTokenAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaFactusDto(codigo, HttpSimulado.Elemento(json)));
        using var servicios = CrearServicios();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicios.GetRequiredService<IFactusTokenProvider>().ObtenerAccessTokenAsync(default));
        Assert.Equal(1, _cache.Renovacion.CurrentCount);
    }

    [Fact]
    public async Task EsperaDeRenovacionEsCancelable()
    {
        await _cache.Renovacion.WaitAsync();
        using var servicios = CrearServicios();
        using var cts = new CancellationTokenSource();
        var tarea = servicios.GetRequiredService<IFactusTokenProvider>().ObtenerAccessTokenAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tarea);
        _cache.Renovacion.Release();
    }

    [Fact]
    public void InvalidacionConservaRefresh()
    {
        _cache.Guardar("a", "r", 3600);
        _cache.InvalidarAccessToken();
        Assert.Equal(("a", "r", DateTimeOffset.MinValue), _cache.Leer());
    }
}
