using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Inventario;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Application.Services.Inventario;

public sealed class RepuestosOrden(
    IRepuestosOrdenRepository repuestos, IInventarioRepository inventario,
    IEscritorInventario escritor, IAppLockManager bloqueos, IPoliticaGarantia politica) : IRepuestosOrden
{
    private const int MaximoResultados = 20;
    private const int MaximoTermino = 100;
    private const int MaximoMotivo = 200;
    private const int MaximoUnidades = 100;
    private const int MaximoPorOrden = 30;

    public Task<IReadOnlyList<RepuestoOrdenDto>> ConsultarAsync(int idOrden, CancellationToken cancellationToken) =>
        repuestos.ConsultarAsync(idOrden, cancellationToken);

    public Task<IReadOnlyList<RepuestoDisponibleDto>> BuscarAsync(string? termino, CancellationToken cancellationToken) =>
        termino?.Trim() is { Length: >= 2 and <= MaximoTermino } texto
            ? repuestos.BuscarAsync(texto, MaximoResultados, cancellationToken)
            : throw new ArgumentException($"Escribe entre 2 y {MaximoTermino} caracteres.");

    public async Task<IReadOnlyList<UnidadDisponibleDto>> UnidadesAsync(int idProducto, CancellationToken cancellationToken) =>
        (await inventario.DisponiblesAsync(idProducto, cancellationToken)).Take(MaximoUnidades).ToList();

    // El mismo formulario enviado dos veces no aparta otra unidad.
    public async Task<bool> YaReservadoAsync(ReservarRepuestoDto dto, CancellationToken cancellationToken)
    {
        var previos = await inventario.MovimientosDeAsync(dto.Operacion, cancellationToken);
        if (previos.Count == 0) return false;
        if (!previos.All(m => m.Tipo == TipoMovimientoEnum.RESERVA && m.IdOrdenServicio == dto.OrdenId
                && m.IdProducto == dto.IdProducto && (dto.IdUnidad ?? m.IdLoteProducto) == m.IdLoteProducto))
            throw new InvalidOperationException("Esta reserva ya se registró con otros datos. Recarga la página.");
        // Un reenvío que llega después de liberarla no debe decir que sigue reservada.
        var activos = (await repuestos.EnEstadoAsync(dto.OrdenId, EstadoOrdenServicioProductoEnum.RESERVADO, cancellationToken))
            .Concat(await repuestos.EnEstadoAsync(dto.OrdenId, EstadoOrdenServicioProductoEnum.INSTALADO, cancellationToken));
        return activos.Any(r => r.IdLoteProducto == previos[0].IdLoteProducto)
            ? true
            : throw new InvalidOperationException("Ese repuesto se reservó y después cambió. Recarga la página y búscalo de nuevo.");
    }

    public async Task<string> ReservarAsync(
        ReservarRepuestoDto dto, OrdenServicio orden, string usuario, CancellationToken cancellationToken)
    {
        // Evita que una sola orden deje sin existencias a las ventas y a los demás técnicos.
        if ((await repuestos.ConsultarAsync(orden.IdOrdenServicio, cancellationToken)).Count(r => r.Estado is
                EstadoOrdenServicioProductoEnum.RESERVADO or EstadoOrdenServicioProductoEnum.INSTALADO) >= MaximoPorOrden)
            throw new InvalidOperationException($"Una orden admite máximo {MaximoPorOrden} repuestos.");
        // Antes de elegir, para que dos órdenes a la vez no tomen la misma unidad.
        await bloqueos.TomarAsync(BloqueoOrden.Producto(dto.IdProducto));
        var disponibles = await inventario.DisponiblesAsync(dto.IdProducto, cancellationToken);
        var unidad = disponibles.FirstOrDefault(d => dto.IdUnidad is null || d.IdLoteProducto == dto.IdUnidad)
            ?? throw new InvalidOperationException("Ese repuesto ya no está disponible. Búscalo de nuevo.");
        var plazo = (await repuestos.PlazosAsync([dto.IdProducto], cancellationToken)).Single();
        var repuesto = new OrdenServicioDetalleProducto
        {
            IdOrdenServicio = orden.IdOrdenServicio, IdProducto = dto.IdProducto, IdLoteProducto = unidad.IdLoteProducto,
            Cantidad = 1, PrecioUnitario = await repuestos.PrecioAsync(dto.IdProducto, cancellationToken),
            GarantiaDias = politica.Predeterminado(plazo.Condicion, plazo.GarantiaDias)
        };
        repuestos.Agregar(repuesto);
        await MoverAsync(OperacionInventario.Reservar, [repuesto], orden, usuario,
            $"Reserva para la orden {orden.Codigo}", cancellationToken, dto.Operacion);
        return $"Repuesto reservado: {repuesto.Producto.Nombre} ({unidad.Serial}).";
    }

    public async Task<string> CambiarAsync(
        CambiarRepuestoDto dto, OrdenServicio orden, string usuario, CancellationToken cancellationToken)
    {
        var repuesto = await repuestos.ObtenerAsync(orden.IdOrdenServicio, dto.IdRepuesto, cancellationToken)
            ?? throw new InvalidOperationException("Ese repuesto no es de esta orden.");
        var motivo = Motivo(dto);
        var (estado, texto) = Destino(dto.Accion, repuesto.Estado);
        repuesto.Estado = estado;
        // Instalar y retirar no mueven cantidades: la unidad sigue reservada y en el local.
        if (dto.Accion == AccionRepuesto.Liberar)
            await MoverAsync(OperacionInventario.LiberarReserva, [repuesto], orden, usuario,
                $"Liberado de la orden {orden.Codigo}", cancellationToken);
        if (dto.Accion == AccionRepuesto.ReportarDefecto)
            await MoverAsync(OperacionInventario.BloquearDefecto, [repuesto], orden, usuario,
                $"Orden {orden.Codigo}. {motivo}", cancellationToken);
        var unidad = repuesto.LoteProducto.Serial ?? repuesto.LoteProducto.NumeroLote;
        return $"{texto}: {repuesto.Producto.Nombre} ({unidad}).{(motivo is null ? "" : $" Motivo: {motivo}")}";
    }

    // CANCELADO: volvió a existencias. DEVUELTO: se apartó por defecto y no vuelve a estar disponible.
    private static (EstadoOrdenServicioProductoEnum Estado, string Texto) Destino(
        AccionRepuesto accion, EstadoOrdenServicioProductoEnum actual) => (accion, actual) switch
    {
        (AccionRepuesto.Instalar, EstadoOrdenServicioProductoEnum.RESERVADO) =>
            (EstadoOrdenServicioProductoEnum.INSTALADO, "Repuesto instalado"),
        (AccionRepuesto.Retirar, EstadoOrdenServicioProductoEnum.INSTALADO) =>
            (EstadoOrdenServicioProductoEnum.RESERVADO, "Repuesto retirado"),
        (AccionRepuesto.Liberar, EstadoOrdenServicioProductoEnum.RESERVADO) =>
            (EstadoOrdenServicioProductoEnum.CANCELADO, "Repuesto liberado"),
        (AccionRepuesto.Liberar, EstadoOrdenServicioProductoEnum.INSTALADO) =>
            throw new InvalidOperationException("El repuesto está instalado. Retíralo antes de liberarlo."),
        (AccionRepuesto.ReportarDefecto, EstadoOrdenServicioProductoEnum.RESERVADO or EstadoOrdenServicioProductoEnum.INSTALADO) =>
            (EstadoOrdenServicioProductoEnum.DEVUELTO, "Repuesto apartado por defecto"),
        _ => throw new InvalidOperationException("El repuesto ya cambió. Recarga la página.")
    };

    private static string? Motivo(CambiarRepuestoDto dto)
    {
        if (dto.Accion is AccionRepuesto.Instalar or AccionRepuesto.Liberar) return null;
        var motivo = TextNormalization.CollapseOptional(dto.Motivo)
            ?? throw new ArgumentException("Escribe el motivo.");
        return motivo.Length <= MaximoMotivo
            ? motivo
            : throw new ArgumentException($"El motivo no puede superar {MaximoMotivo} caracteres.");
    }

    public async Task<IReadOnlyList<string>> AjustarGarantiasAsync(
        int idOrden, IReadOnlyList<PlazoRepuestoDto> plazos, CancellationToken cancellationToken)
    {
        var cambios = new List<string>();
        if (plazos.Count == 0) return cambios;
        var consultados = (await repuestos.ConsultarAsync(idOrden, cancellationToken)).Where(r => r.Estado is
            EstadoOrdenServicioProductoEnum.RESERVADO or EstadoOrdenServicioProductoEnum.INSTALADO).ToDictionary(r => r.Id);
        foreach (var plazo in plazos)
        {
            if (!consultados.TryGetValue(plazo.IdRepuesto, out var actual))
                throw new InvalidOperationException("Un repuesto de la orden cambió. Recarga la página.");
            if (actual.GarantiaDias == plazo.Dias) continue;
            politica.Exigir(plazo.Dias, actual.Condicion);
            (await repuestos.ObtenerAsync(idOrden, plazo.IdRepuesto, cancellationToken))!.GarantiaDias = plazo.Dias;
            cambios.Add($"{actual.Producto} ({actual.Serial}): de {actual.GarantiaDias?.ToString() ?? "sin plazo"} a {plazo.Dias} días.");
        }
        return cambios;
    }

    public async Task ExigirSinReservasAsync(int idOrden, CancellationToken cancellationToken)
    {
        if ((await repuestos.EnEstadoAsync(idOrden, EstadoOrdenServicioProductoEnum.RESERVADO, cancellationToken)).Count > 0)
            throw new InvalidOperationException(
                "La orden tiene repuestos reservados sin instalar. Instálalos o libéralos antes de registrar el resultado.");
    }

    public async Task EntregarAsync(OrdenServicio orden, string usuario, CancellationToken cancellationToken)
    {
        var instalados = await repuestos.EnEstadoAsync(
            orden.IdOrdenServicio, EstadoOrdenServicioProductoEnum.INSTALADO, cancellationToken);
        if (instalados.Count == 0) return;
        foreach (var repuesto in instalados) repuesto.Estado = EstadoOrdenServicioProductoEnum.ENTREGADO;
        try
        {
            await MoverAsync(OperacionInventario.ConsumirEnOrden, instalados, orden, usuario,
                $"Entrega de la orden {orden.Codigo}", cancellationToken);
        }
        // El texto original es técnico y viene en inglés: no es para el usuario.
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException or DbUpdateException })
        {
            throw new InvalidOperationException("Otra persona está moviendo estos productos. Inténtalo de nuevo.", ex);
        }
    }

    private Task MoverAsync(OperacionInventario operacion, IReadOnlyList<OrdenServicioDetalleProducto> movidos,
        OrdenServicio orden, string usuario, string motivo, CancellationToken cancellationToken, Guid? clave = null) =>
        escritor.AplicarAsync(operacion, movidos.Select(r => new UnidadInventarioDto(r.IdLoteProducto)).ToList(),
            new(clave ?? Guid.NewGuid(), usuario, motivo, orden.IdOrdenServicio), cancellationToken);
}
