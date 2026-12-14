using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed class UnidadesInventarioService(
    IExistenciasRepository existencias, IInventarioRepository inventario, IEscritorInventario escritor,
    ITransactionManager transacciones, IAppLockManager bloqueos, IFechaServidorService fechaServidor) : IUnidadesInventarioService
{
    public const string RegistroRevision = "Revisión de unidad", RegistroSolicitudBaja = "Solicitud de baja de unidad";
    // Con este texto empieza el movimiento de ingreso: Garantías lo busca para aceptar una unidad nueva.
    public const string TextoReposicion = "Reposición del proveedor";
    private const int MaximoMotivo = 180;

    public Task<UnidadInventarioDetalleDto?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        existencias.UnidadAsync(id, cancellationToken);

    public async Task CambiarAsync(CambiarUnidadDto dto, string idUsuario, CancellationToken cancellationToken)
    {
        var motivo = Validar(dto.Operacion, idUsuario, dto.Motivo);
        if (AccionesUnidad.SoloAdministrador(dto.Accion) && !dto.EsAdministrador)
            throw new InvalidOperationException("Ese cambio lo registra solo el Administrador. Puedes solicitar la baja.");
        await using var transaccion = await transacciones.BeginTransactionAsync();
        // El mismo bloqueo que usa Garantías para esta unidad. Va antes que el del producto, que toma el escritor.
        await bloqueos.TomarAsync($"garantias:lote:{dto.IdLoteProducto}");
        var unidad = await existencias.UnidadAsync(dto.IdLoteProducto, cancellationToken)
            ?? throw new KeyNotFoundException("Unidad no encontrada.");
        if (await YaAplicadoAsync(dto, unidad, cancellationToken)) return;
        if (Convert.ToBase64String(unidad.Version) != dto.Version)
            throw new InvalidOperationException("La unidad cambió mientras la revisabas. Mira cómo quedó y decide de nuevo.");
        if (!AccionesUnidad.Permitidas(unidad).Contains(dto.Accion))
            throw new InvalidOperationException(unidad.ReclamoAbierto
                ? "La unidad tiene un reclamo con el proveedor sin terminar. Resuélvelo y registra su destino antes."
                : "La unidad no admite ese cambio en su estado actual.");

        if (dto.Accion == AccionUnidad.Reincorporar) await ExigirPiezaUnicaAsync(unidad, cancellationToken);
        if (dto.Accion is AccionUnidad.IniciarRevision or AccionUnidad.SolicitarBaja)
            await RegistrarSinMovimientoAsync(dto, unidad, motivo, idUsuario, cancellationToken);
        await GuardarAsync(() => dto.Accion == AccionUnidad.SolicitarBaja
            ? inventario.GuardarAsync(cancellationToken)
            : escritor.AplicarAsync(AccionesUnidad.Operacion(dto.Accion), [new(dto.IdLoteProducto)],
                new(dto.Operacion, idUsuario, Compensa(dto.Accion, unidad) + motivo), cancellationToken));
        await transaccion.CommitAsync();
    }

    private async Task<bool> YaAplicadoAsync(
        CambiarUnidadDto dto, UnidadInventarioDetalleDto unidad, CancellationToken cancellationToken)
    {
        if (dto.Accion == AccionUnidad.IniciarRevision) return unidad.Revision?.Operacion == dto.Operacion;
        if (dto.Accion == AccionUnidad.SolicitarBaja) return unidad.BajaSolicitada?.Operacion == dto.Operacion;
        var previos = await inventario.MovimientosDeAsync(dto.Operacion, cancellationToken);
        if (previos.Count == 0) return false;
        var esperado = TransicionUnidad.De(AccionesUnidad.Operacion(dto.Accion)).Movimiento;
        return previos.All(m => m.IdLoteProducto == dto.IdLoteProducto && m.Tipo == esperado)
            ? true
            : throw new InvalidOperationException("Este cambio ya se registró con otros datos. Recarga la página.");
    }

    // Mientras estuvo de baja, la misma pieza pudo registrarse como otra unidad.
    private async Task ExigirPiezaUnicaAsync(UnidadInventarioDetalleDto unidad, CancellationToken cancellationToken)
    {
        if (unidad.SerialFabricante is not { } serial) return;
        await bloqueos.TomarAsync(BloqueoOrden.Producto(unidad.IdProducto));
        if (await inventario.SerialPropioAsync(unidad.IdProducto, [serial], cancellationToken) is not null)
            throw new InvalidOperationException($"El serial de fábrica {serial} ya está en el inventario, en otra unidad.");
    }

    // Deja escrito qué movimiento corrige. El original no se toca (RF-INV-15).
    private static string Compensa(AccionUnidad accion, UnidadInventarioDetalleDto unidad) =>
        accion == AccionUnidad.Reincorporar && unidad.Movimientos.FirstOrDefault() is { } original
            ? $"Corrige el movimiento {original.Id} del {original.Fecha:dd/MM/yyyy}. "
            : "";

    private async Task RegistrarSinMovimientoAsync(CambiarUnidadDto dto, UnidadInventarioDetalleDto unidad,
        string motivo, string idUsuario, CancellationToken cancellationToken)
    {
        var revision = dto.Accion == AccionUnidad.IniciarRevision;
        inventario.Agregar(new Auditoria
        {
            Tabla = "LotesProducto", RegistroId = dto.IdLoteProducto, IdUsuario = idUsuario, Modulo = "Inventario",
            Accion = AccionAuditoriaEnum.UPDATE, Observacion = revision ? RegistroRevision : RegistroSolicitudBaja,
            CreatedAt = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken),
            ValoresAnteriores = JsonSerializer.Serialize(new { Estado = unidad.Estado.ToString() }),
            ValoresNuevos = JsonSerializer.Serialize(new
            {
                Evento = revision ? "Revisión" : "Solicitud de baja", Detalle = motivo,
                Estado = revision ? nameof(EstadoLoteProductoEnum.EN_REVISION) : unidad.Estado.ToString(), dto.Operacion,
                UltimoMovimiento = unidad.Movimientos.FirstOrDefault()?.Id
            })
        });
    }

    public async Task<IReadOnlyList<int>> IngresarAsync(
        IngresoPropioDto dto, string idUsuario, CancellationToken cancellationToken)
    {
        var motivo = Validar(dto.Operacion, idUsuario, dto.Motivo);
        if (dto.CostoUnitario == 0 && !dto.ConfirmaCostoCero)
            throw new ArgumentException("Escribe el costo, o confirma que de verdad es cero.");
        IReadOnlyList<int> creadas = [];
        await using var transaccion = await transacciones.BeginTransactionAsync();
        await GuardarAsync(async () => creadas = await escritor.IngresarPropiasAsync(
            new(dto.IdProducto, dto.Cantidad, dto.CostoUnitario, dto.SerialesFabricante),
            new(dto.Operacion, idUsuario, $"{Texto(dto.Origen)}. {motivo}"), cancellationToken));
        await transaccion.CommitAsync();
        return creadas;
    }

    private static string Texto(OrigenIngreso origen) => origen switch
    {
        OrigenIngreso.Recuperacion => "Recuperación",
        OrigenIngreso.Retoma => "Retoma",
        OrigenIngreso.Desarme => "Desarme",
        OrigenIngreso.Reposicion => TextoReposicion,
        _ => throw new ArgumentException("Selecciona de dónde viene la unidad.")
    };

    private static string Validar(Guid operacion, string idUsuario, string? motivo)
    {
        if (operacion == Guid.Empty || string.IsNullOrWhiteSpace(idUsuario))
            throw new ArgumentException("No se pudo identificar la operación. Vuelve a abrir el formulario.");
        var texto = TextNormalization.CollapseOptional(motivo) ?? throw new ArgumentException("Escribe el motivo.");
        return texto.Length <= MaximoMotivo
            ? texto
            : throw new ArgumentException($"El motivo no puede superar {MaximoMotivo} caracteres.");
    }

    private static async Task GuardarAsync(Func<Task> guardar)
    {
        try
        {
            await guardar();
        }
        // El texto original es técnico y viene en inglés: no es para el usuario.
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException or DbUpdateException })
        {
            throw new InvalidOperationException("Otra persona cambió estos datos. Recarga la página e inténtalo de nuevo.", ex);
        }
    }
}
