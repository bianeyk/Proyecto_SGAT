using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Entities;
using SGAT.SGAT.Domain.Enums;
using System.Data;

namespace SGAT.Application.Services;

public sealed class OrdenServicioService(
    IOrdenServicioRepository repository, ITransactionManager transactions) : IOrdenServicioService
{
    public Task<PagedResult<OrdenServicioDto>> ConsultarAsync(FiltroOrdenDto filtro, CancellationToken cancellationToken = default)
    {
        var termino = Texto(filtro.Termino, 100);
        if (termino is { Length: < 2 }) throw new ArgumentException("Escribe al menos 2 caracteres.");
        if (filtro.Estado <= 0) throw new ArgumentException("Estado inválido.");
        return repository.ConsultarAsync(filtro with { Termino = termino, Pagina = Math.Clamp(filtro.Pagina, 1, 1000) }, cancellationToken);
    }

    public Task<OrdenServicioDto?> DetalleAsync(int id, CancellationToken cancellationToken = default) =>
        repository.DetalleAsync(id, cancellationToken);

    public Task<IReadOnlyList<OpcionOrdenDto>> EstadosAsync(CancellationToken cancellationToken = default) =>
        repository.EstadosAsync(cancellationToken);

    public Task<IReadOnlyList<OpcionOrdenDto>> EquiposAsync(string termino, CancellationToken cancellationToken = default)
    {
        var texto = Texto(termino, 100);
        if (texto is null || texto.Length < 2) throw new ArgumentException("Escribe entre 2 y 100 caracteres.");
        return repository.EquiposAsync(texto, cancellationToken);
    }

    public async Task<OrdenServicioDto> CrearAsync(CrearOrdenServicioDto dto, string idUsuarioCrea)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidarUsuario(idUsuarioCrea);
        await using var transaction = await transactions.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await repository.EquipoActivoAsync(dto.IdEquipo, default))
            throw new ArgumentException("Selecciona un equipo activo de un cliente activo.");
        var estados = await EstadosAsync();
        var estado = estados.SingleOrDefault(e => e.Id == dto.IdEstadoServicio)
            ?? throw new ArgumentException("Selecciona un estado válido del catálogo.");
        var equipo = await repository.ObtenerEquipoAsync(dto.IdEquipo, default)
            ?? throw new ArgumentException("El equipo no existe.");
        equipo.IdEstadoServicio = estado.Id;
        var orden = await ConstruirOrdenAsync(dto, idUsuarioCrea);
        RegistrarHistorial(orden, idUsuarioCrea, "Orden registrada.");
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
        return (await DetalleAsync(orden.IdOrdenServicio))!;
    }

    private async Task<OrdenServicio> ConstruirOrdenAsync(CrearOrdenServicioDto dto, string usuario)
    {
        ValidarFecha(dto.FechaPrometida, DateTime.Today);
        return new OrdenServicio
        {
            IdEquipo = dto.IdEquipo, IdUsuarioCrea = usuario,
            Codigo = await repository.GenerarCodigoAsync(), Prioridad = Prioridad(dto.Prioridad),
            FechaPrometida = dto.FechaPrometida, Diagnostico = Texto(dto.Diagnostico, 2000),
            Observaciones = Texto(dto.Observaciones, 2000)
        };
    }

    public async Task ActualizarAsync(int id, EditarOrdenDto dto, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(dto.Usuario);
        var orden = await ObtenerEditableAsync(id, dto.Version, cancellationToken);
        ValidarFecha(dto.FechaPrometida, orden.FechaIngreso.Date);
        orden.Prioridad = Prioridad(dto.Prioridad);
        orden.FechaPrometida = dto.FechaPrometida;
        orden.Observaciones = Texto(dto.Observaciones, 2000);
        RegistrarHistorial(orden, dto.Usuario, "Datos de recepción actualizados.");
        await repository.PersistirAsync(orden, cancellationToken);
    }

    public async Task<bool> CambiarEstadoAsync(int id, CambiarEstadoDto dto, string idUsuario)
    {
        ValidarUsuario(idUsuario);
        await using var transaction = await transactions.BeginTransactionAsync(IsolationLevel.Serializable);
        var orden = await ObtenerEditableAsync(id, dto.Version, default);
        var estados = await EstadosAsync();
        var actual = estados.Single(e => e.Id == orden.Equipo.IdEstadoServicio).Nombre;
        var destino = estados.SingleOrDefault(e => e.Id == dto.IdEstadoServicio)?.Nombre;
        ValidarTransicion(actual, destino);
        if (destino == "CANCELADO" && await repository.TieneMovimientosAsync(id, default))
            throw new InvalidOperationException("No se puede cancelar una orden con facturas, pagos o productos asociados.");
        AplicarEstado(orden, dto, destino!);
        RegistrarHistorial(orden, idUsuario, Texto(dto.Comentario, 1000) ?? $"Cambio a {destino}.");
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
        return true;
    }

    private async Task<OrdenServicio> ObtenerEditableAsync(int id, string version, CancellationToken cancellationToken)
    {
        var orden = await repository.ObtenerAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Orden no encontrada.");
        if (string.IsNullOrEmpty(version) || version != Convert.ToBase64String(orden.Version))
            throw new InvalidOperationException("La orden cambió. Recarga la página antes de guardar.");
        var estado = (await EstadosAsync(cancellationToken)).Single(e => e.Id == orden.Equipo.IdEstadoServicio).Nombre;
        if (estado is "ENTREGADO" or "CANCELADO")
            throw new InvalidOperationException("Una orden entregada o cancelada conserva su historial y no se puede modificar.");
        return orden;
    }

    private static void ValidarTransicion(string actual, string? destino)
    {
        var permitido = destino == "CANCELADO" || (actual, destino) switch
        {
            ("RECIBIDO", "DIAGNOSTICO") => true,
            ("DIAGNOSTICO", "EN_REPARACION" or "BODEGA" or "LISTO") => true,
            ("EN_REPARACION", "BODEGA" or "LISTO") => true,
            ("BODEGA", "DIAGNOSTICO" or "EN_REPARACION") => true,
            ("LISTO", "ENTREGADO") => true,
            _ => false
        };
        if (!permitido) throw new ArgumentException("La transición de estado no está permitida.");
    }

    private static void AplicarEstado(OrdenServicio orden, CambiarEstadoDto dto, string destino)
    {
        orden.Equipo.IdEstadoServicio = dto.IdEstadoServicio;
        if (destino is "LISTO" or "ENTREGADO" or "CANCELADO") orden.FechaCierre = DateTime.Now;
    }

    private static void RegistrarHistorial(OrdenServicio orden, string usuario, string comentario) =>
        orden.HistorialesServicio.Add(new HistorialServicio
        { IdEstadoServicio = orden.Equipo.IdEstadoServicio, IdUsuario = usuario, Comentario = comentario });

    private static PrioridadEnum Prioridad(string? valor) =>
        Enum.TryParse<PrioridadEnum>(valor, out var prioridad) && Enum.IsDefined(prioridad)
            ? prioridad : throw new ArgumentException("Selecciona una prioridad válida.");

    private static void ValidarFecha(DateTime? fecha, DateTime minimo)
    {
        if (fecha.HasValue && fecha.Value.Date < minimo)
            throw new ArgumentException("La fecha prometida no puede ser anterior al ingreso.");
    }

    private static void ValidarUsuario(string usuario)
    {
        if (string.IsNullOrWhiteSpace(usuario)) throw new ArgumentException("Usuario no válido.");
    }

    private static string? Texto(string? valor, int limite)
    {
        if (valor?.Length > limite) throw new ArgumentException($"El texto no puede superar {limite} caracteres.");
        return TextNormalization.CollapseOptional(valor);
    }

    public Task<OrdenServicioDto?> GetByIdAsync(int id) => DetalleAsync(id);
    public async Task<IEnumerable<OrdenServicioDto>> GetTodasAsync() => await repository.ListarAsync(null, default);
    public async Task<IEnumerable<OrdenServicioDto>> GetByTecnicoAsync(string idUsuario) =>
        await repository.ListarAsync(idUsuario, default);
}
