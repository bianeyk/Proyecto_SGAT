using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Infrastructure.Services;

public sealed class FactusService(HttpClient cliente, IFactusTokenProvider proveedorToken) : IFactusService
{
    public Task<RespuestaFactusDto> VerEmpresaAsync(CancellationToken cancellationToken) =>
        ConsultarAsync("v2/companies", cancellationToken);

    public async Task<RespuestaFactusDto> ActualizarEmpresaAsync(
        ActualizarEmpresaFactusDto empresa, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Put, "v2/companies")
        {
            Content = JsonContent.Create(empresa)
        };
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> ActualizarLogoEmpresaAsync(
        Stream imagen, string nombreArchivo, string tipoContenido, CancellationToken cancellationToken)
    {
        using var contenido = new MultipartFormDataContent();
        var archivo = new StreamContent(imagen);
        archivo.Headers.ContentType = new MediaTypeHeaderValue(tipoContenido);
        contenido.Add(archivo, "image", Path.GetFileName(nombreArchivo));

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "v2/companies/logo")
        {
            Content = contenido
        };
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> CrearYValidarAsync(JsonElement factura, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "v2/bills/validate");
        solicitud.Content = JsonContent.Create(factura);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> CrearNotaCreditoAsync(JsonElement notaCredito, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "v2/credit-notes/validate");
        solicitud.Content = JsonContent.Create(notaCredito);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> ReemplazarNotaCreditoPendienteAsync(
        string referencia, JsonElement notaCredito, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referencia) || referencia is "." or "..")
            return Error(400, "Indica la referencia de la nota crédito pendiente.");

        var eliminacion = await EliminarNotaCreditoNoValidadaAsync(referencia, cancellationToken);
        if (eliminacion.CodigoHttp is < 200 or >= 300)
            return eliminacion;

        return await CrearNotaCreditoAsync(notaCredito, cancellationToken);
    }

    public async Task<RespuestaFactusDto> EliminarNotaCreditoNoValidadaAsync(
        string referencia, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referencia) || referencia is "." or "..")
            return Error(400, "Indica un código de referencia válido.");

        var ruta = $"v2/credit-notes/reference/{Uri.EscapeDataString(referencia)}";
        using var solicitud = new HttpRequestMessage(HttpMethod.Delete, ruta);
        solicitud.Content = new ByteArrayContent([]);
        solicitud.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> CrearNotaDebitoAsync(JsonElement notaDebito, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "v2/debit-notes/validate");
        solicitud.Content = JsonContent.Create(notaDebito);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> EliminarNotaDebitoNoValidadaAsync(
        string referencia, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referencia) || referencia is "." or "..")
            return Error(400, "Indica un código de referencia válido.");

        var ruta = $"v2/debit-notes/reference/{Uri.EscapeDataString(referencia)}";
        using var solicitud = new HttpRequestMessage(HttpMethod.Delete, ruta);
        solicitud.Content = new ByteArrayContent([]);
        solicitud.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public Task<RespuestaFactusDto> VerNotaDebitoPorNumeroAsync(
        string numero, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Task.FromResult(Error(400, "Indica un número de nota débito válido."));

        var ruta = $"v2/debit-notes/{Uri.EscapeDataString(numero)}";
        return ConsultarAsync(ruta, cancellationToken);
    }

    public Task<RespuestaFactusDto> DescargarPdfNotaDebitoAsync(
        string numero, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Task.FromResult(Error(400, "Indica un número de nota débito válido."));

        var ruta = $"v2/debit-notes/{Uri.EscapeDataString(numero)}/download-pdf";
        return ConsultarAsync(ruta, cancellationToken);
    }

    public async Task<RespuestaFactusDto> EnviarCorreoNotaDebitoAsync(
        string numero, EnviarCorreoNotaDebitoFactusDto destinatario, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Error(400, "Indica un número de nota débito válido.");
        if (!string.IsNullOrWhiteSpace(destinatario.PdfBase64Encoded) &&
            !EsBase64Valido(destinatario.PdfBase64Encoded))
            return Error(400, "El PDF debe estar codificado correctamente en Base64.");

        var ruta = $"v2/debit-notes/{Uri.EscapeDataString(numero)}/send-email";
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, ruta);
        solicitud.Content = JsonContent.Create(destinatario);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public Task<RespuestaFactusDto> ListarAsync(IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken)
        => ListarDocumentosAsync("v2/bills", filtros, cancellationToken);

    public Task<RespuestaFactusDto> ListarNotasCreditoAsync(
        IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken) =>
        ListarDocumentosAsync("v2/credit-notes", filtros, cancellationToken);

    public Task<RespuestaFactusDto> ListarNotasDebitoAsync(
        IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken) =>
        ListarDocumentosAsync("v2/debit-notes", filtros, cancellationToken);

    private Task<RespuestaFactusDto> ListarDocumentosAsync(
        string rutaBase, IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken)
    {
        var parametros = filtros.Select(filtro =>
            $"{Uri.EscapeDataString(filtro.Key)}={Uri.EscapeDataString(filtro.Value ?? string.Empty)}");
        var ruta = filtros.Count == 0 ? rutaBase : $"{rutaBase}?{string.Join("&", parametros)}";
        return ConsultarAsync(ruta, cancellationToken);
    }

    public Task<RespuestaFactusDto> VerNotaCreditoPorNumeroAsync(string numero, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Task.FromResult(Error(400, "Indica un número de nota crédito válido."));

        var ruta = $"v2/credit-notes/{Uri.EscapeDataString(numero)}";
        return ConsultarAsync(ruta, cancellationToken);
    }

    public Task<RespuestaFactusDto> DescargarPdfNotaCreditoAsync(string numero, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Task.FromResult(Error(400, "Indica un número de nota crédito válido."));

        var ruta = $"v2/credit-notes/{Uri.EscapeDataString(numero)}/download-pdf";
        return ConsultarAsync(ruta, cancellationToken);
    }

    public async Task<RespuestaFactusDto> EnviarCorreoNotaCreditoAsync(
        string numero, EnviarCorreoNotaCreditoFactusDto destinatario, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Error(400, "Indica un número de nota crédito válido.");
        if (!string.IsNullOrWhiteSpace(destinatario.PdfBase64Encoded) &&
            !EsBase64Valido(destinatario.PdfBase64Encoded))
            return Error(400, "El PDF debe estar codificado correctamente en Base64.");

        var ruta = $"v2/credit-notes/{Uri.EscapeDataString(numero)}/send-email";
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, ruta);
        solicitud.Content = JsonContent.Create(destinatario);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    private static bool EsBase64Valido(string contenido)
    {
        Span<byte> buffer = stackalloc byte[3];
        return Convert.TryFromBase64String(contenido, buffer, out _) ||
            Convert.TryFromBase64String(contenido, new byte[contenido.Length], out _);
    }

    public Task<RespuestaFactusDto> VerPorNumeroAsync(string numero, CancellationToken cancellationToken) =>
        ConsultarFacturaAsync(numero, string.Empty, cancellationToken);

    public Task<RespuestaFactusDto> DescargarPdfAsync(string numero, CancellationToken cancellationToken) =>
        ConsultarFacturaAsync(numero, "/download-pdf", cancellationToken);

    public async Task<RespuestaFactusDto> EnviarCorreoAsync(string numero, EnviarCorreoFactusDto destinatario, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Error(400, "Indica un número de factura válido.");

        var ruta = $"v2/bills/{Uri.EscapeDataString(numero)}/send-email";
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, ruta);
        solicitud.Content = JsonContent.Create(destinatario);
        return await EnviarAsync(solicitud, cancellationToken);
    }

    private static bool NumeroInvalido(string numero) =>
        string.IsNullOrWhiteSpace(numero) || numero is "." or "..";

    private async Task<RespuestaFactusDto> ConsultarFacturaAsync(string numero, string sufijo, CancellationToken cancellationToken)
    {
        if (NumeroInvalido(numero))
            return Error(400, "Indica un número de factura válido.");

        var ruta = $"v2/bills/{Uri.EscapeDataString(numero)}{sufijo}";
        return await ConsultarAsync(ruta, cancellationToken);
    }

    private async Task<RespuestaFactusDto> ConsultarAsync(string ruta, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Get, ruta);
        solicitud.Content = new ByteArrayContent([]);
        solicitud.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return await EnviarAsync(solicitud, cancellationToken);
    }

    public async Task<RespuestaFactusDto> EliminarNoValidadaAsync(string referencia, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referencia) || referencia is "." or "..")
            return Error(400, "Indica un código de referencia válido.");

        var ruta = $"v2/bills/destroy/reference/{Uri.EscapeDataString(referencia)}";
        using var solicitud = new HttpRequestMessage(HttpMethod.Delete, ruta);
        solicitud.Content = new ByteArrayContent([]);
        solicitud.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return await EnviarAsync(solicitud, cancellationToken);
    }

    private async Task<RespuestaFactusDto> EnviarAsync(HttpRequestMessage solicitud, CancellationToken cancellationToken)
    {
        string token;
        try
        {
            token = await proveedorToken.ObtenerAccessTokenAsync(cancellationToken);
        }
        catch (InvalidOperationException)
        {
            return Error(503, "No fue posible obtener un token vigente de Factus. Verifica las credenciales configuradas.");
        }

        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        solicitud.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var respuesta = await cliente.SendAsync(solicitud, cancellationToken);
            if (solicitud.Method == HttpMethod.Delete && respuesta.Content.Headers.ContentLength == 0)
                return new((int)respuesta.StatusCode, default);

            var texto = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(texto))
                return new((int)respuesta.StatusCode, default);

            var contenido = JsonSerializer.Deserialize<JsonElement>(texto);
            return new((int)respuesta.StatusCode, contenido);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Error(504, "Factus no respondió a tiempo. Verifica la misma referencia antes de reintentar.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return Error(502, "No se obtuvo una respuesta JSON válida de Factus.");
        }
    }

    private static RespuestaFactusDto Error(int codigo, string mensaje) =>
        new(codigo, JsonSerializer.SerializeToElement(new { message = mensaje }));
}
