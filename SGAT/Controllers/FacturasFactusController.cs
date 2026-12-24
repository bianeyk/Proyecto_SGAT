using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SGAT.Application.DTOs.Factura;
using SGAT.Application.Interfaces.Services;

namespace SGAT.Web.Controllers;

[ApiController]
[Authorize(Roles = "Administrador,Gerente")]
[Route("api/factus/facturas")]
public sealed class FacturasFactusController(IFactusService factus) : ControllerBase
{
    [HttpGet("~/api/factus/empresa")]
    public async Task<IActionResult> VerEmpresaAsync(CancellationToken cancellationToken)
    {
        var respuesta = await factus.VerEmpresaAsync(cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("validar")]
    [Consumes("application/json")]
    [RequestSizeLimit(1_048_576)]
    public async Task<IActionResult> CrearYValidarAsync([FromBody] JsonElement factura, CancellationToken cancellationToken)
    {
        if (factura.ValueKind != JsonValueKind.Object ||
            !factura.TryGetProperty("reference_code", out var referencia) ||
            referencia.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(referencia.GetString()))
            return BadRequest(new { message = "La factura debe incluir un reference_code de texto no vacío." });

        var respuesta = await factus.CrearYValidarAsync(factura, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("~/api/factus/notas-credito/validar")]
    [Consumes("application/json")]
    public async Task<IActionResult> CrearNotaCreditoAsync(
        [FromBody] JsonElement notaCredito, CancellationToken cancellationToken)
    {
        if (!EsNotaCreditoValida(notaCredito))
            return BadRequest(new
            {
                message = "La nota crédito no contiene los campos obligatorios requeridos por Factus."
            });

        var respuesta = await factus.CrearNotaCreditoAsync(notaCredito, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPut("~/api/factus/notas-credito/{referencia}/reemplazar")]
    [Consumes("application/json")]
    public async Task<IActionResult> ReemplazarNotaCreditoPendienteAsync(
        [FromRoute] string referencia, [FromBody] JsonElement notaCredito, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referencia) || referencia is "." or "..")
            return BadRequest(new { message = "Indica la referencia de la nota crédito que se reemplazará." });
        if (!EsNotaCreditoValida(notaCredito))
            return BadRequest(new
            {
                message = "La nota crédito corregida no contiene los campos obligatorios requeridos por Factus."
            });

        var respuesta = await factus.ReemplazarNotaCreditoPendienteAsync(referencia, notaCredito, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpDelete("~/api/factus/notas-credito/{referencia}")]
    public async Task<IActionResult> EliminarNotaCreditoNoValidadaAsync(
        [FromRoute] string referencia, CancellationToken cancellationToken)
    {
        var respuesta = await factus.EliminarNotaCreditoNoValidadaAsync(referencia, cancellationToken);
        if (respuesta.Contenido.ValueKind == JsonValueKind.Undefined)
            return StatusCode(respuesta.CodigoHttp);

        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-credito/{numero}")]
    public async Task<IActionResult> VerNotaCreditoPorNumeroAsync(
        [FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.VerNotaCreditoPorNumeroAsync(numero, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-credito/{numero}/descargar-pdf")]
    public async Task<IActionResult> DescargarPdfNotaCreditoAsync(
        [FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.DescargarPdfNotaCreditoAsync(numero, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("~/api/factus/notas-credito/{numero}/enviar-correo")]
    [Consumes("application/json")]
    public async Task<IActionResult> EnviarCorreoNotaCreditoAsync(
        [FromRoute] string numero, [FromBody] EnviarCorreoNotaCreditoFactusDto destinatario,
        CancellationToken cancellationToken)
    {
        var respuesta = await factus.EnviarCorreoNotaCreditoAsync(numero, destinatario, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    private static bool EsNotaCreditoValida(JsonElement nota) =>
        nota.ValueKind == JsonValueKind.Object &&
        TieneTexto(nota, "reference_code") &&
        TieneTexto(nota, "correction_concept_code") &&
        (EsNotaSinReferencia(nota) || TieneTexto(nota, "bill_number")) &&
        (!EsNotaSinReferencia(nota) || TieneObjetoConCampos(nota, "billing_period",
            "start_date", "start_time", "end_date", "end_time")) &&
        TieneCamposTexto(nota, "customer", "identification_document_code", "identification",
            "legal_organization_code") &&
        TienePagosValidos(nota) &&
        TieneItemsValidos(nota);

    [HttpPost("~/api/factus/notas-debito/validar")]
    [Consumes("application/json")]
    public async Task<IActionResult> CrearNotaDebitoAsync(
        [FromBody] JsonElement notaDebito, CancellationToken cancellationToken)
    {
        if (!EsNotaDebitoValida(notaDebito))
            return BadRequest(new
            {
                message = "La nota débito no contiene los campos obligatorios requeridos por Factus."
            });

        var respuesta = await factus.CrearNotaDebitoAsync(notaDebito, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpDelete("~/api/factus/notas-debito/{referencia}")]
    public async Task<IActionResult> EliminarNotaDebitoNoValidadaAsync(
        [FromRoute] string referencia, CancellationToken cancellationToken)
    {
        var respuesta = await factus.EliminarNotaDebitoNoValidadaAsync(referencia, cancellationToken);
        if (respuesta.Contenido.ValueKind == JsonValueKind.Undefined)
            return StatusCode(respuesta.CodigoHttp);

        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-debito/{numero}")]
    public async Task<IActionResult> VerNotaDebitoPorNumeroAsync(
        [FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.VerNotaDebitoPorNumeroAsync(numero, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-debito/{numero}/descargar-pdf")]
    public async Task<IActionResult> DescargarPdfNotaDebitoAsync(
        [FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.DescargarPdfNotaDebitoAsync(numero, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpPost("~/api/factus/notas-debito/{numero}/enviar-correo")]
    [Consumes("application/json")]
    public async Task<IActionResult> EnviarCorreoNotaDebitoAsync(
        [FromRoute] string numero, [FromBody] EnviarCorreoNotaDebitoFactusDto destinatario,
        CancellationToken cancellationToken)
    {
        var respuesta = await factus.EnviarCorreoNotaDebitoAsync(numero, destinatario, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    private static bool EsNotaDebitoValida(JsonElement nota) =>
        nota.ValueKind == JsonValueKind.Object &&
        TieneTexto(nota, "reference_code") &&
        TieneTexto(nota, "correction_concept_code") &&
        (EsNotaDebitoSinReferencia(nota) || TieneTexto(nota, "bill_number")) &&
        (!EsNotaDebitoSinReferencia(nota) || TieneObjetoConCampos(nota, "billing_period",
            "start_date", "start_time", "end_date", "end_time")) &&
        TienePagosValidos(nota) &&
        TieneItemsDebitoValidos(nota) &&
        (!nota.TryGetProperty("customer", out var cliente) ||
            TieneCamposTexto(nota, "customer", "identification_document_code", "identification",
                "legal_organization_code"));

    private static bool TieneItemsDebitoValidos(JsonElement objeto) =>
        objeto.TryGetProperty("items", out var items) &&
        items.ValueKind == JsonValueKind.Array &&
        items.GetArrayLength() > 0 &&
        items.EnumerateArray().All(item =>
            TieneTexto(item, "code_reference") &&
            TieneTexto(item, "name") &&
            TieneTexto(item, "quantity") &&
            TieneTexto(item, "price") &&
            TieneTexto(item, "unit_measure_code") &&
            TieneTexto(item, "standard_code") &&
            TieneArregloNoVacio(item, "taxes"));

    private static bool TieneObjetoConCampos(JsonElement objeto, string propiedad, params string[] campos) =>
        objeto.TryGetProperty(propiedad, out var valor) &&
        valor.ValueKind == JsonValueKind.Object &&
        campos.All(campo => TieneTexto(valor, campo));

    private static bool EsNotaDebitoSinReferencia(JsonElement objeto) =>
        objeto.TryGetProperty("customization_id", out var valor) &&
        valor.ValueKind == JsonValueKind.String &&
        valor.GetString() == "32";

    private static bool TieneTexto(JsonElement objeto, string propiedad) =>
        objeto.ValueKind == JsonValueKind.Object &&
        objeto.TryGetProperty(propiedad, out var valor) &&
        valor.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(valor.GetString());

    private static bool TieneCamposTexto(JsonElement objeto, string propiedad, params string[] campos) =>
        objeto.TryGetProperty(propiedad, out var valor) &&
        valor.ValueKind == JsonValueKind.Object &&
        campos.All(campo => TieneTexto(valor, campo));

    private static bool TienePagosValidos(JsonElement objeto) =>
        objeto.TryGetProperty("payment_details", out var pagos) &&
        pagos.ValueKind == JsonValueKind.Array &&
        pagos.GetArrayLength() > 0 &&
        pagos.EnumerateArray().All(pago =>
            TieneTexto(pago, "payment_form") &&
            TieneTexto(pago, "payment_method_code") &&
            TieneTexto(pago, "amount"));

    private static bool TieneItemsValidos(JsonElement objeto) =>
        objeto.TryGetProperty("items", out var items) &&
        items.ValueKind == JsonValueKind.Array &&
        items.GetArrayLength() > 0 &&
        items.EnumerateArray().All(item =>
            TieneTexto(item, "note") &&
            TieneTexto(item, "code_reference") &&
            TieneTexto(item, "name") &&
            TieneTexto(item, "quantity") &&
            TieneTexto(item, "price") &&
            TieneTexto(item, "unit_measure_code") &&
            TieneTexto(item, "standard_code") &&
            TieneArregloNoVacio(item, "taxes"));

    private static bool TieneArregloNoVacio(JsonElement objeto, string propiedad) =>
        objeto.TryGetProperty(propiedad, out var valor) &&
        valor.ValueKind == JsonValueKind.Array &&
        valor.GetArrayLength() > 0;

    private static bool EsNotaSinReferencia(JsonElement objeto) =>
        objeto.TryGetProperty("customization_id", out var valor) &&
        valor.ValueKind == JsonValueKind.String &&
        valor.GetString() == "22";

    private static readonly string[] ParametrosListado =
    [
        "filter[identification]", "filter[names]", "filter[number]", "filter[prefix]",
        "filter[reference_code]", "filter[status]", "filter[per_page]",
        "filter[created_at][start_date]", "filter[created_at][end_date]", "page"
    ];

    [HttpGet]
    public async Task<IActionResult> ListarAsync(CancellationToken cancellationToken)
    {
        if (!TryObtenerFiltros(out var filtros, out var error)) return error!;

        var respuesta = await factus.ListarAsync(filtros, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-credito")]
    public async Task<IActionResult> ListarNotasCreditoAsync(CancellationToken cancellationToken)
    {
        if (!TryObtenerFiltros(out var filtros, out var error)) return error!;

        var respuesta = await factus.ListarNotasCreditoAsync(filtros, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("~/api/factus/notas-debito")]
    public async Task<IActionResult> ListarNotasDebitoAsync(CancellationToken cancellationToken)
    {
        if (!TryObtenerFiltros(out var filtros, out var error)) return error!;

        var respuesta = await factus.ListarNotasDebitoAsync(filtros, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    private bool TryObtenerFiltros(
        out IReadOnlyDictionary<string, string?> filtros, out IActionResult? error)
    {
        var valores = new Dictionary<string, string?>();
        foreach (var parametro in ParametrosListado)
        {
            if (!Request.Query.TryGetValue(parametro, out var queryValues)) continue;
            if (queryValues.Count != 1)
            {
                filtros = valores;
                error = BadRequest(new { message = $"Indica un solo valor para {parametro}." });
                return false;
            }

            valores.Add(parametro, queryValues[0]);
        }

        filtros = valores;
        error = null;
        return true;
    }

    [HttpGet("{numero}")]
    public async Task<IActionResult> VerPorNumeroAsync([FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.VerPorNumeroAsync(numero, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpGet("{numero}/descargar-pdf")]
    public async Task<IActionResult> DescargarPdfAsync([FromRoute] string numero, CancellationToken cancellationToken)
    {
        var respuesta = await factus.DescargarPdfAsync(numero, cancellationToken);
        if (respuesta.CodigoHttp < 200 || respuesta.CodigoHttp >= 300)
            return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);

        if (!respuesta.Contenido.TryGetProperty("data", out var datos) ||
            !datos.TryGetProperty("pdf_base_64_encoded", out var contenidoPdf) ||
            contenidoPdf.ValueKind != JsonValueKind.String)
            return StatusCode(502, new { message = "Factus no devolvió un PDF válido." });

        try
        {
            var bytes = Convert.FromBase64String(contenidoPdf.GetString()!);
            var nombre = datos.TryGetProperty("file_name", out var archivo) &&
                         archivo.ValueKind == JsonValueKind.String &&
                         !string.IsNullOrWhiteSpace(archivo.GetString())
                ? archivo.GetString()!
                : $"factura-{numero}";

            return File(bytes, "application/pdf", $"{nombre}.pdf");
        }
        catch (FormatException)
        {
            return StatusCode(502, new { message = "Factus devolvió un contenido PDF inválido." });
        }
    }

    [HttpPost("{numero}/enviar-correo")]
    [Consumes("application/json")]
    public async Task<IActionResult> EnviarCorreoAsync([FromRoute] string numero,
        [FromBody] EnviarCorreoFactusDto destinatario, CancellationToken cancellationToken)
    {
        var respuesta = await factus.EnviarCorreoAsync(numero, destinatario, cancellationToken);
        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }

    [HttpDelete("{referencia}")]
    public async Task<IActionResult> EliminarNoValidadaAsync([FromRoute] string referencia, CancellationToken cancellationToken)
    {
        var respuesta = await factus.EliminarNoValidadaAsync(referencia, cancellationToken);
        if (respuesta.Contenido.ValueKind == JsonValueKind.Undefined)
            return StatusCode(respuesta.CodigoHttp);

        return StatusCode(respuesta.CodigoHttp, respuesta.Contenido);
    }
}
