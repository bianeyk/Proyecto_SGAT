using System.Text.Json;
using SGAT.Application.DTOs.Factura;

namespace SGAT.Application.Interfaces.Services;

public interface IFactusService
{
    Task<RespuestaFactusDto> VerEmpresaAsync(CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ActualizarEmpresaAsync(
        ActualizarEmpresaFactusDto empresa, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ActualizarLogoEmpresaAsync(
        Stream imagen, string nombreArchivo, string tipoContenido, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> CrearYValidarAsync(JsonElement factura, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> CrearNotaCreditoAsync(JsonElement notaCredito, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ReemplazarNotaCreditoPendienteAsync(
        string referencia, JsonElement notaCredito, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EliminarNotaCreditoNoValidadaAsync(string referencia, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> VerNotaCreditoPorNumeroAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> DescargarPdfNotaCreditoAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EnviarCorreoNotaCreditoAsync(
        string numero, EnviarCorreoNotaCreditoFactusDto destinatario, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> CrearNotaDebitoAsync(JsonElement notaDebito, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EliminarNotaDebitoNoValidadaAsync(
        string referencia, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> VerNotaDebitoPorNumeroAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> DescargarPdfNotaDebitoAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EnviarCorreoNotaDebitoAsync(
        string numero, EnviarCorreoNotaDebitoFactusDto destinatario, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ListarAsync(IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ListarNotasCreditoAsync(
        IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> ListarNotasDebitoAsync(
        IReadOnlyDictionary<string, string?> filtros, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> VerPorNumeroAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> DescargarPdfAsync(string numero, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EnviarCorreoAsync(string numero, EnviarCorreoFactusDto destinatario, CancellationToken cancellationToken);
    Task<RespuestaFactusDto> EliminarNoValidadaAsync(string referencia, CancellationToken cancellationToken);
}
