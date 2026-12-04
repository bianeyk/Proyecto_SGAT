using System.Text.Json;

namespace SGAT.Application.DTOs.Factura;

public sealed record RespuestaFactusDto(int CodigoHttp, JsonElement Contenido);
