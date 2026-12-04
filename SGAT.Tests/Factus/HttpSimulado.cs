using System.Net;
using System.Text;
using System.Text.Json;

namespace SGAT.Tests.Factus;

internal sealed class HttpSimulado : HttpMessageHandler
{
    public List<(string Metodo, string Ruta, string? Token, string Cuerpo, string? Tipo)> Solicitudes { get; } = [];
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder { get; set; } =
        (_, _) => Task.FromResult(Json(200, "{}"));

    public HttpClient CrearCliente() => new(this) { BaseAddress = new Uri("https://factus.test/") };

    public static HttpResponseMessage Json(int codigo, string contenido) => new((HttpStatusCode)codigo)
    {
        Content = new StringContent(contenido, Encoding.UTF8, "application/json")
    };

    public static JsonElement Elemento(string json) => JsonSerializer.Deserialize<JsonElement>(json);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var cuerpo = request.Content is null ? "" : await request.Content.ReadAsStringAsync(token);
        Solicitudes.Add((request.Method.Method, request.RequestUri!.PathAndQuery,
            request.Headers.Authorization?.ToString(), cuerpo, request.Content?.Headers.ContentType?.MediaType));
        return await Responder(request, token);
    }
}
