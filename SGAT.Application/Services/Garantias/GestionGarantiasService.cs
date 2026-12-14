using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Garantias;

public sealed partial class GestionGarantiasService(
    IGarantiasRepository consultas, ICambiosGarantiasRepository cambios,
    IInventarioGarantiasRepository inventario, ITransactionManager transacciones,
    IAppLockManager bloqueos, IGarantiasContexto contexto,
    IEscritorInventario escritor, IPoliticaGarantia politica,
    ILogger<GestionGarantiasService> logger) : IGestionGarantiasService
{
    private static readonly TimeZoneInfo ZonaColombia = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");

    private string Actor => contexto.IdGestor ?? throw new UnauthorizedAccessException();
    internal static DateTime AhoraColombia() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaColombia);

    // Toda unidad se mueve con el escritor de Inventario, en esta misma transacción (RF-INV-16).
    private Task MoverAsync(OperacionInventario operacion, IReadOnlyList<UnidadInventarioDto> unidades,
        ContextoInventarioDto movimiento, CancellationToken ct)
        => EnInventarioAsync(() => escritor.AplicarAsync(operacion, unidades, movimiento, ct));

    private async Task EnInventarioAsync(Func<Task> mover)
    {
        try
        {
            await mover();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            logger.LogWarning(error, "Inventario rechazó una operación de Garantías.");
            throw new GarantiaOperacionException(error.InnerException is DbException or DbUpdateException
                ? "No se pudo confirmar la operación. Consulte el registro antes de reintentar." : error.Message);
        }
    }

    private Task<T> EjecutarAsync<T>(IEnumerable<string> recursos, Func<Task<T>> operacion, CancellationToken ct)
    {
        _ = Actor;
        return EjecutarTransaccionAsync(recursos, operacion, ct);
    }

    // Quien la llame comprueba antes el permiso: gestor en EjecutarAsync, técnico en CambiarComoTecnicoAsync.
    private Task<T> EjecutarTransaccionAsync<T>(IEnumerable<string> recursos, Func<Task<T>> operacion, CancellationToken ct)
        => EjecutarConManejoPersistenciaAsync(async () =>
        {
            ct.ThrowIfCancellationRequested();
            await using var transaccion = await transacciones.BeginTransactionAsync();
            foreach (var recurso in recursos.Distinct().Order(StringComparer.Ordinal))
                await AdquirirBloqueoAsync(recurso);
            var resultado = await operacion();
            await cambios.GuardarCambiosAsync(ct);
            await transaccion.CommitAsync();
            return resultado;
        });

    private async Task<T> EjecutarConManejoPersistenciaAsync<T>(Func<Task<T>> operacion)
    {
        try
        {
            return await operacion();
        }
        catch (DbUpdateConcurrencyException error)
        {
            logger.LogWarning(error, "Conflicto de concurrencia al guardar una operación de Garantías.");
            throw new GarantiaOperacionException("El registro cambió. Vuelva a cargarlo antes de continuar.");
        }
        catch (DbUpdateException error) when (DatabaseErrorHelper.IsUniqueConstraintViolation(error))
        {
            logger.LogWarning(error, "Conflicto de unicidad al guardar una operación de Garantías.");
            throw new GarantiaOperacionException("La operación entra en conflicto con un registro existente.");
        }
        catch (Exception error) when (error is DbUpdateException or DbException)
        {
            logger.LogError(error, "Error de persistencia en una operación de Garantías.");
            throw new GarantiaOperacionException("No se pudo confirmar la operación. Consulte el registro antes de reintentar.");
        }
    }

    private async Task AdquirirBloqueoAsync(string recurso)
    {
        try
        {
            await bloqueos.AcquireLockAsync(recurso);
        }
        catch (InvalidOperationException error)
        {
            logger.LogWarning(error, "No se pudo adquirir un bloqueo para una operación de Garantías.");
            throw new GarantiaOperacionException("No se pudo obtener el bloqueo. Vuelva a consultar el registro e intente de nuevo.");
        }
    }

    private Auditoria Auditar(string tabla, int id, string operacion, object datos, bool alta = false)
    {
        var auditoria = new Auditoria
        {
            Tabla = tabla, RegistroId = id, IdUsuario = Actor, Modulo = "Garantias",
            Observacion = operacion, ValoresNuevos = JsonSerializer.Serialize(datos),
            Accion = alta ? AccionAuditoriaEnum.INSERT : AccionAuditoriaEnum.UPDATE,
            CreatedAt = AhoraColombia()
        };
        cambios.Agregar(auditoria);
        return auditoria;
    }

    private async Task<int> GuardarAltaAsync(Func<int> obtenerId, string tabla, string operacion, object datos, CancellationToken ct)
    {
        await cambios.GuardarCambiosAsync(ct);
        var id = obtenerId();
        Auditar(tabla, id, operacion, datos, alta: true);
        return id;
    }

    private static void Validar(object solicitud)
    {
        var errores = new List<ValidationResult>();
        if (!Validator.TryValidateObject(solicitud, new ValidationContext(solicitud), errores, true))
            throw new GarantiaOperacionException(errores[0].ErrorMessage ?? "Verifique los datos de la solicitud.");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion)
            throw new GarantiaOperacionException(mensaje);
    }

    private static void ComprobarVersion(byte[] actual, byte[]? esperada)
        => Exigir(esperada is { Length: 8 } && actual.AsSpan().SequenceEqual(esperada),
            "El registro cambió. Vuelva a cargarlo antes de continuar.");

    private static DateTime FechaEfectiva(DateTime? fecha)
    {
        Exigir(fecha.HasValue && fecha.Value <= AhoraColombia(), "Indique una fecha efectiva que no sea futura.");
        return DateTime.SpecifyKind(fecha.GetValueOrDefault(), DateTimeKind.Unspecified);
    }

    private string ClaveOperacion(string operacion, Guid id)
    {
        Exigir(id != Guid.Empty, "Identificador de operación inválido.");
        var actor = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Actor)));
        return $"{operacion}:{actor}:{id:N}";
    }

    private static string HuellaSolicitud<T>(T solicitud)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(solicitud)));

    private async Task<int?> BuscarReintentoAsync(string clave, string huella, CancellationToken ct, string? claveAnterior = null)
    {
        var anterior = await cambios.BuscarOperacionAsync(clave, ct);
        if (anterior is null && claveAnterior is not null)
            anterior = await cambios.BuscarOperacionAsync(claveAnterior, ct);
        if (anterior is null)
            return null;
        Exigir(CoincideHuella(anterior.ValoresNuevos, huella),
            "La operación ya fue registrada con datos distintos o sin huella verificable. Consulte el registro.");
        return anterior.RegistroId;
    }

    private bool CoincideHuella(string? datos, string huella)
    {
        if (datos is null)
            return false;
        try
        {
            using var documento = JsonDocument.Parse(datos);
            var raiz = documento.RootElement;
            return raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("HuellaSolicitud", out var registrada)
                && registrada.ValueKind == JsonValueKind.String && registrada.GetString() == huella;
        }
        catch (JsonException error)
        {
            logger.LogWarning(error, "No se pudo interpretar la auditoría de un reintento de Garantías.");
            return false;
        }
    }

    private static T Existente<T>(T? recurso) where T : class
        => recurso ?? throw new GarantiaOperacionException("El recurso solicitado no está disponible.");
}
