using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;
using System.Data;
using System.Text.Json;

namespace SGAT.Application.Services;

public sealed partial class OrdenServicioService(
    IOrdenServicioRepository repository,
    ITransactionManager transactions,
    IAppLockManager bloqueos,
    IFechaServidorService fechaServidor,
    IRepuestosOrden repuestos,
    ICoberturasOrden coberturas,
    IServicioRepository servicios,
    IPoliticaGarantia politica) : IOrdenServicioService
{
    private const string OrdenCerrada = "Una orden entregada o cancelada conserva su historial y no se puede modificar.";

    public Task<PagedResult<OrdenServicioDto>> ConsultarAsync(FiltroOrdenDto filtro, CancellationToken cancellationToken = default)
    {
        var termino = Texto(filtro.Termino, 100);
        if (termino is { Length: < 2 }) throw new ArgumentException("Escribe al menos 2 caracteres.");
        if (filtro.Estado <= 0) throw new ArgumentException("Estado inválido.");
        return repository.ConsultarAsync(filtro with { Termino = termino, Pagina = Math.Clamp(filtro.Pagina, 1, 1000) }, cancellationToken);
    }

    public async Task<OrdenServicioDto?> DetalleAsync(int id, CancellationToken cancellationToken = default)
    {
        var orden = await repository.DetalleAsync(id, cancellationToken);
        if (orden is null || orden.EsGarantia || !orden.IdEquipo.HasValue) return orden;
        orden.AdmiteEdicion = !orden.FechaEntrega.HasValue
            && orden.IdEstadoServicio is not (EstadosServicioSistema.Entregado or EstadosServicioSistema.Cancelado);
        orden.AdmiteReasignacion = orden.IdTecnico is not null && !orden.FechaEntrega.HasValue
            && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado && !EstadoAtencion.TieneResultado(orden.EstadoOrden);
        orden.CostoPorConfirmar = orden.AdmiteEdicion && !EstadoAtencion.TieneResultado(orden.EstadoOrden)
            && await repository.TieneRegistroTallerAsync(id, RegistroTaller.Reevaluacion, cancellationToken);
        orden.Facturas = await repository.FacturasAsync(id, cancellationToken);
        orden.Repuestos = (await repuestos.ConsultarAsync(id, cancellationToken)).Where(r => r.Estado is not
            (EstadoOrdenServicioProductoEnum.CANCELADO or EstadoOrdenServicioProductoEnum.DEVUELTO)).ToList();
        orden.Servicios = await servicios.DeOrdenAsync(id, cancellationToken);
        var datos = await repository.DatosCierreAsync(id, cancellationToken);
        orden.CubiertaPorGarantia = datos.CubiertaPorGarantia;
        orden.AdmiteFactura = AdmiteFactura(orden);
        var vigentes = orden.Facturas.Where(f => f.Vigente).ToList();
        orden.Saldo = datos.Saldo(orden.IdEstadoServicio == EstadosServicioSistema.Cancelado ? 0 : orden.CostoTotal);
        orden.Pagado = vigentes.Count > 0 ? vigentes.Sum(f => f.Total - f.Saldo) : datos.PagadoSinFactura;
        orden.ExigeMotivoSinCobro = orden.AdmiteEdicion && SinCobro(orden.CostoTotal, datos)
            && await repository.TieneCobrablesAsync(id, cancellationToken);
        if (orden.FechaEntrega.HasValue)
            orden.EntregaSinCobro = RegistroTaller.Detalle(
                await repository.UltimoRegistroTallerAsync(id, RegistroTaller.EntregaSinCobro, cancellationToken));
        if (orden is { FechaEntrega: not null, FechaCierreAdministrativo: null })
            orden.PendientesCierre = CierreAdministrativo.Pendientes(entregada: true,
                orden.IdEstadoServicio == EstadosServicioSistema.Cancelado, orden.EstadoOrden, orden.CostoTotal, datos);
        var destinos = EstadoAtencion.DestinosCustodia(
            orden.IdEstadoServicio, orden.EstadoOrden, orden.IdEstadoEquipo, orden.FechaEntrega.HasValue);
        orden.Destinos = (await EstadosAsync(cancellationToken)).Where(e => destinos.Contains(e.Id)).ToList();
        return orden;
    }

    private static bool AdmiteFactura(OrdenServicioDto orden) =>
        orden.CostoTotal > 0
        && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado
        && EstadoAtencion.TieneResultado(orden.EstadoOrden) && !orden.Facturas.Any(f => f.Vigente)
        && !orden.CubiertaPorGarantia;

    // Un técnico ve los importes solo de las órdenes que tiene a su cargo.
    public async Task<OrdenServicioDto?> DetalleParaTecnicoAsync(
        int id, string idTecnico, CancellationToken cancellationToken = default)
    {
        var orden = await DetalleAsync(id, cancellationToken);
        if (orden is null) return orden;
        // Ni el responsable ve facturas o saldos: al bajar el saldo se deduciría cada pago.
        orden.Facturas = [];
        orden.Repuestos = [];
        orden.Servicios = [];
        orden.ExigeMotivoSinCobro = false;
        orden.EntregaSinCobro = null;
        orden.AdmiteFactura = false;
        orden.Saldo = 0;
        orden.Pagado = 0;
        orden.ConCredito = false;
        orden.VenceCredito = null;
        if (orden.PendientesCierre.Count > 0)
            orden.PendientesCierre = ["Quedan obligaciones por resolver. Las revisa el Administrador o el Gerente."];
        if (orden.IdTecnico == idTecnico) return orden;
        orden.CostosVisibles = false;
        orden.AdmiteEdicion = false;
        orden.CostoTotal = 0;
        orden.CostoPorConfirmar = false;
        orden.Historial = orden.Historial
            .Select(h => h with { Comentario = CostoEnHistorial.Quitar(h.Comentario) }).ToList();
        return orden;
    }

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
        await bloqueos.AcquireLockAsync($"orden:equipo:{dto.IdEquipo}");
        if (!await repository.EquipoActivoAsync(dto.IdEquipo, default))
            throw new ArgumentException("Selecciona un equipo activo de un cliente activo.");
        if (await repository.OrdenActivaAsync(dto.IdEquipo, default) is { } activa)
            throw new InvalidOperationException(activa.Entregada
                ? $"La orden {activa.Codigo} ya fue entregada, pero falta su cierre administrativo. Consúltala para ver qué está pendiente."
                : $"El equipo tiene activa la orden {activa.Codigo}. Registra su entrega antes de abrir otra.");
        var equipo = await repository.ObtenerEquipoAsync(dto.IdEquipo, default)
            ?? throw new ArgumentException("El equipo no existe.");
        var ahoraServidor = await fechaServidor.ObtenerFechaHoraActualAsync();
        var orden = await ConstruirOrdenAsync(dto, idUsuarioCrea, equipo, ahoraServidor);
        EstadoAtencion.AplicarProgreso(orden, EstadoOrden.PendienteRevision, esVigente: true);
        RegistrarHistorial(orden, orden.IdEstadoServicio, idUsuarioCrea, "Orden registrada.", ahoraServidor);
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
        return (await DetalleAsync(orden.IdOrdenServicio))!;
    }

    private async Task<OrdenServicio> ConstruirOrdenAsync(CrearOrdenServicioDto dto, string usuario, Equipo equipo, DateTime ahoraServidor)
    {
        ValidarFechaPrometidaCreacion(dto.FechaPrometida, ahoraServidor.Date);
        return new OrdenServicio
        {
            IdEquipo = equipo.IdEquipo,
            Equipo = equipo,
            IdUsuarioCrea = usuario,
            Codigo = await repository.GenerarCodigoAsync(),
            Prioridad = Prioridad(dto.Prioridad),
            FechaIngreso = ahoraServidor,
            FechaPrometida = dto.FechaPrometida?.Date,
            Diagnostico = Texto(dto.Diagnostico, 2000),
            Observaciones = Texto(dto.Observaciones, 2000)
        };
    }

    public async Task ActualizarAsync(int id, EditarOrdenDto dto, CancellationToken cancellationToken = default)
    {
        ValidarUsuario(dto.Usuario);
        var orden = await ObtenerEditableAsync(id, dto.Version, cancellationToken);
        if (!dto.EsGestor && orden.DiagnosticoTecnico?.TecnicoId != dto.Usuario)
            throw new InvalidOperationException("Solo el técnico responsable puede editar esta orden.");
        var ahoraServidor = await fechaServidor.ObtenerFechaHoraActualAsync(cancellationToken);
        ValidarFechaPrometidaEdicion(dto.FechaPrometida, orden.FechaPrometida, orden.FechaIngreso.Date, ahoraServidor.Date);
        var anterior = new DatosGenerales(orden.Prioridad.ToString(), orden.FechaPrometida?.Date, orden.Observaciones);
        var nuevo = new DatosGenerales(
            Prioridad(dto.Prioridad).ToString(), dto.FechaPrometida?.Date, Texto(dto.Observaciones, 2000));
        if (nuevo == anterior) return;
        orden.Prioridad = Prioridad(nuevo.Prioridad);
        orden.FechaPrometida = nuevo.FechaPrometida;
        orden.Observaciones = nuevo.Observaciones;
        var detalle = DescribirCambios(anterior, nuevo);
        repository.RegistrarCambio(orden, RegistroEdicion(id, anterior, nuevo, detalle, dto.Usuario, ahoraServidor));
        RegistrarHistorial(orden, orden.IdEstadoServicio, dto.Usuario, detalle, ahoraServidor);
        await repository.PersistirAsync(orden, cancellationToken);
    }

    private sealed record DatosGenerales(string Prioridad, DateTime? FechaPrometida, string? Observaciones);

    private static string DescribirCambios(DatosGenerales anterior, DatosGenerales nuevo)
    {
        static string Fecha(DateTime? fecha) => fecha?.ToString("dd/MM/yyyy") ?? "sin fecha";
        static string Nota(string? texto) => texto is null ? "vacías" : texto.Length > 300 ? $"\"{texto[..300]}...\"" : $"\"{texto}\"";
        var cambios = new List<string>();
        if (nuevo.Prioridad != anterior.Prioridad)
            cambios.Add($"Prioridad: de {anterior.Prioridad} a {nuevo.Prioridad}.");
        if (nuevo.FechaPrometida != anterior.FechaPrometida)
            cambios.Add($"Fecha prometida: de {Fecha(anterior.FechaPrometida)} a {Fecha(nuevo.FechaPrometida)}.");
        if (nuevo.Observaciones != anterior.Observaciones)
            cambios.Add($"Observaciones: de {Nota(anterior.Observaciones)} a {Nota(nuevo.Observaciones)}.");
        return string.Join(" ", cambios);
    }

    // El historial recorta las observaciones largas. Aquí quedan completas.
    private static Auditoria RegistroEdicion(int id, DatosGenerales anterior, DatosGenerales nuevo,
        string detalle, string usuario, DateTime ahoraServidor) => new()
    {
        Tabla = "OrdenesServicio", RegistroId = id, IdUsuario = usuario, Modulo = "Ordenes",
        Accion = AccionAuditoriaEnum.UPDATE, Observacion = "Edición de datos generales", CreatedAt = ahoraServidor,
        ValoresAnteriores = JsonSerializer.Serialize(anterior),
        ValoresNuevos = JsonSerializer.Serialize(new
        { Evento = "Edición", Detalle = detalle, nuevo.Prioridad, nuevo.FechaPrometida, nuevo.Observaciones })
    };

    public async Task<bool> CambiarEstadoAsync(int id, CambiarEstadoDto dto, string idUsuario)
    {
        ValidarUsuario(idUsuario);
        // Taller, Facturación, Pagos y Garantías toman el mismo bloqueo de la orden, así que basta ReadCommitted.
        // Con Serializable, dos entregas a la vez se interbloquean en el inventario.
        await using var transaction = await transactions.BeginTransactionAsync();
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(id));
        var orden = await ObtenerVersionadaAsync(id, dto.Version, default);
        ValidarCustodia(orden, dto.IdEstadoServicio);
        var comentario = ComentarioCustodia(dto);
        var entrega = dto.IdEstadoServicio == EstadosServicioSistema.Entregado;
        // Una orden cancelada devuelve el equipo sin nada que cobrar ni que cubrir.
        var datos = entrega && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado
            ? await repository.DatosCierreAsync(id, default) : null;
        var motivoSinCobro = datos is null ? null : await ExigirCobroAsync(orden, datos, dto.MotivoSinCobro);
        if (dto.IdEstadoServicio == EstadosServicioSistema.Cancelado && await repository.TieneMovimientosAsync(id, default))
            throw new InvalidOperationException("No se puede cancelar una orden con facturas, pagos, crédito o repuestos. Los repuestos los libera antes el técnico responsable; si la orden ya tiene resultado, primero la reevalúa.");
        // Antes de cambiar la orden, porque el inventario guarda sus propios cambios.
        if (entrega) await repuestos.EntregarAsync(orden, idUsuario, default);
        var ahoraServidor = await fechaServidor.ObtenerFechaHoraActualAsync();
        var esVigente = await repository.EsAtencionVigenteAsync(orden, default);
        EstadoAtencion.AplicarCustodia(orden, dto.IdEstadoServicio, esVigente);
        if (entrega)
        {
            orden.FechaEntrega = ahoraServidor < orden.FechaIngreso ? orden.FechaIngreso : ahoraServidor;
            if (datos is not null) await coberturas.IniciarAsync(orden, datos.CubiertaPorGarantia, default);
        }
        var destino = (await EstadosAsync()).Single(e => e.Id == dto.IdEstadoServicio).Nombre;
        RegistrarHistorial(orden, dto.IdEstadoServicio, idUsuario,
            comentario ?? $"Cambio a {destino}.", ahoraServidor);
        if (motivoSinCobro is not null) ConfirmarSinCobro(orden, motivoSinCobro, idUsuario, ahoraServidor);
        if (orden.FechaEntrega.HasValue && (await PendientesCierreAsync(orden)).Count == 0)
            await AplicarCierreAsync(orden, idUsuario, ahoraServidor);
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
        return true;
    }

    public async Task CerrarAsync(int id, string version, string idUsuario)
    {
        ValidarUsuario(idUsuario);
        await using var transaction = await transactions.BeginTransactionAsync(IsolationLevel.Serializable);
        await bloqueos.TomarAsync(RegistroTaller.Bloqueo(id));
        var orden = await ObtenerOrdinariaAsync(id, version, default);
        if (orden.FechaCierreAdministrativo.HasValue)
            throw new InvalidOperationException("La orden ya tiene su cierre administrativo.");
        var pendientes = await PendientesCierreAsync(orden);
        if (pendientes.Count > 0)
            throw new InvalidOperationException("No se puede cerrar. " + string.Join(" ", pendientes));
        await AplicarCierreAsync(orden, idUsuario, await fechaServidor.ObtenerFechaHoraActualAsync());
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
    }

    public Task<IReadOnlyList<OpcionTecnicoDto>> TecnicosAsync(CancellationToken cancellationToken = default) =>
        repository.TecnicosAsync(cancellationToken);

    // Solo cambia el responsable. Diagnóstico, avances, repuestos y la garantía vinculada quedan como están.
    public async Task ReasignarTecnicoAsync(int id, ReasignarTecnicoDto dto, string idUsuario)
    {
        ValidarUsuario(idUsuario);
        var motivo = Texto(dto.Motivo, 500) ?? throw new ArgumentException("Escribe el motivo de la reasignación.");
        await using var transaction = await transactions.BeginTransactionAsync(IsolationLevel.Serializable);
        var orden = await ObtenerEditableAsync(id, dto.Version, default);
        var diagnostico = ValidarReasignacion(orden, dto.IdTecnico);
        var tecnicos = await repository.TecnicosAsync(default);
        var nuevo = tecnicos.SingleOrDefault(t => t.Id == dto.IdTecnico)
            ?? throw new ArgumentException("Selecciona un usuario activo con rol Técnico.");
        var anterior = (await repository.DetalleAsync(id, default))!.TecnicoAsignado;
        var ahoraServidor = await fechaServidor.ObtenerFechaHoraActualAsync();
        var detalle = $"Responsable reasignado de {anterior} a {nuevo.Nombre}. Motivo: {motivo}";
        repository.RegistrarCambio(orden, RegistroReasignacion(orden, nuevo, detalle, idUsuario, ahoraServidor));
        diagnostico.TecnicoId = nuevo.Id;
        RegistrarHistorial(orden, orden.IdEstadoServicio, idUsuario, detalle, ahoraServidor);
        await repository.PersistirAsync(orden, default);
        await transaction.CommitAsync();
    }

    private static DiagnosticoTecnico ValidarReasignacion(OrdenServicio orden, string idTecnico)
    {
        if (EstadoAtencion.TieneResultado(orden.EstadoOrden))
            throw new InvalidOperationException("La orden ya tiene resultado técnico y no admite otro responsable.");
        if (orden.DiagnosticoTecnico is null)
            throw new InvalidOperationException("La orden no tiene responsable. Un técnico debe tomarla desde el Taller.");
        if (orden.DiagnosticoTecnico.TecnicoId == idTecnico)
            throw new ArgumentException("Ese técnico ya es el responsable.");
        return orden.DiagnosticoTecnico;
    }

    // El diagnóstico se guarda completo antes del cambio, con el técnico que respondía por él.
    private static Auditoria RegistroReasignacion(OrdenServicio orden, OpcionTecnicoDto nuevo,
        string detalle, string usuario, DateTime ahoraServidor) => new()
    {
        Tabla = "OrdenesServicio", RegistroId = orden.IdOrdenServicio, IdUsuario = usuario, Modulo = "Taller",
        Accion = AccionAuditoriaEnum.UPDATE, Observacion = "Reasignación de técnico", CreatedAt = ahoraServidor,
        ValoresAnteriores = JsonSerializer.Serialize(FotoDiagnostico.De(orden)),
        ValoresNuevos = JsonSerializer.Serialize(new { Evento = "Reasignación", Detalle = detalle, TecnicoId = nuevo.Id })
    };

    private async Task<IReadOnlyList<string>> PendientesCierreAsync(OrdenServicio orden) =>
        CierreAdministrativo.Pendientes(orden.FechaEntrega.HasValue,
            orden.IdEstadoServicio == EstadosServicioSistema.Cancelado, orden.EstadoOrden, orden.CostoTotal,
            await repository.DatosCierreAsync(orden.IdOrdenServicio, default));

    // Cerrar no toca la deuda: con crédito, sigue en Cartera hasta que el cliente pague.
    private async Task AplicarCierreAsync(OrdenServicio orden, string usuario, DateTime ahoraServidor)
    {
        var debe = orden.ValorCredito.HasValue
            && (await repository.DatosCierreAsync(orden.IdOrdenServicio, default)).Saldo(orden.CostoTotal) > 0;
        orden.FechaCierreAdministrativo = ahoraServidor < orden.FechaEntrega ? orden.FechaEntrega : ahoraServidor;
        RegistrarHistorial(orden, orden.IdEstadoServicio, usuario,
            debe ? "Cierre administrativo. El crédito autorizado sigue vigente."
                : "Cierre administrativo: no quedan obligaciones pendientes.", ahoraServidor);
    }

    private async Task<OrdenServicio> ObtenerVersionadaAsync(int id, string version, CancellationToken cancellationToken)
    {
        var orden = await ObtenerOrdinariaAsync(id, version, cancellationToken);
        if (orden.FechaEntrega.HasValue || orden.IdEstadoServicio == EstadosServicioSistema.Entregado)
            throw new InvalidOperationException(OrdenCerrada);
        return orden;
    }

    private async Task<OrdenServicio> ObtenerOrdinariaAsync(int id, string version, CancellationToken cancellationToken)
    {
        var orden = await repository.ObtenerAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Orden no encontrada.");
        if (orden.IdGarantiaCliente.HasValue || orden.Equipo is null)
            throw new InvalidOperationException("Las órdenes de garantía se gestionan desde el módulo Garantías.");
        if (string.IsNullOrEmpty(version) || version != Convert.ToBase64String(orden.Version))
            throw new InvalidOperationException("La orden cambió. Recarga la página antes de guardar.");
        return orden;
    }

    private async Task<OrdenServicio> ObtenerEditableAsync(int id, string version, CancellationToken cancellationToken)
    {
        var orden = await ObtenerVersionadaAsync(id, version, cancellationToken);
        if (orden.IdEstadoServicio == EstadosServicioSistema.Cancelado)
            throw new InvalidOperationException(OrdenCerrada);
        return orden;
    }

    private static void ValidarCustodia(OrdenServicio orden, int destino)
    {
        if (destino is EstadosServicioSistema.Recibido or EstadosServicioSistema.Diagnostico
            or EstadosServicioSistema.EnReparacion or EstadosServicioSistema.Listo)
            throw new ArgumentException("El avance y el resultado técnico los registra el técnico responsable desde el Taller.");
        if (destino == EstadosServicioSistema.Entregado && orden.IdEstadoServicio != EstadosServicioSistema.Cancelado
            && !EstadoAtencion.TieneResultado(orden.EstadoOrden))
            throw new ArgumentException("Falta el resultado técnico. El técnico responsable debe registrarlo antes de la entrega.");
        if (!EstadoAtencion.DestinosCustodia(orden.IdEstadoServicio, orden.EstadoOrden,
                orden.Equipo?.IdEstadoServicio, entregada: false).Contains(destino))
            throw new ArgumentException("La transición de estado no está permitida.");
    }

    // Cancelar exige explicar por qué. En los demás cambios el comentario es opcional.
    private static string? ComentarioCustodia(CambiarEstadoDto dto)
    {
        var comentario = Texto(dto.Comentario, 1000);
        if (dto.IdEstadoServicio != EstadosServicioSistema.Cancelado) return comentario;
        return comentario is null
            ? throw new ArgumentException("Escribe el motivo de la cancelación.")
            : $"Orden cancelada. Motivo: {comentario}";
    }

    private static void RegistrarHistorial(
        OrdenServicio orden, int idEstado, string usuario, string comentario, DateTime ahoraServidor) =>
        orden.HistorialesServicio.Add(new HistorialServicio
        { IdEstadoServicio = idEstado, EstadoOrden = orden.EstadoOrden, IdUsuario = usuario, Comentario = comentario, CreatedAt = ahoraServidor });

    private static PrioridadEnum Prioridad(string? valor) =>
        Enum.TryParse<PrioridadEnum>(valor, out var prioridad) && Enum.IsDefined(prioridad)
            ? prioridad : throw new ArgumentException("Selecciona una prioridad válida.");

    private static void ValidarFechaPrometidaCreacion(DateTime? fecha, DateTime hoyServidor)
    {
        if (!fecha.HasValue) return;
        if (fecha.Value.Date < hoyServidor)
            throw new ArgumentException("La fecha prometida debe ser mayor o igual a la fecha actual.");
        if (fecha.Value.Date > hoyServidor.AddYears(2))
            throw new ArgumentException("La fecha prometida no puede superar los 2 años desde la fecha actual.");
    }

    private static void ValidarFechaPrometidaEdicion(DateTime? fecha, DateTime? fechaAnterior, DateTime fechaIngreso, DateTime hoyServidor)
    {
        if (!fecha.HasValue) return;
        if (fecha.Value.Date < fechaIngreso)
            throw new ArgumentException("La fecha prometida no puede ser anterior a la fecha de ingreso.");
        if (fecha.Value.Date != fechaAnterior?.Date && fecha.Value.Date < hoyServidor)
            throw new ArgumentException("La nueva fecha prometida debe ser mayor o igual a la fecha actual.");
        if (fecha.Value.Date > hoyServidor.AddYears(2))
            throw new ArgumentException("La fecha prometida no puede superar los 2 años desde la fecha actual.");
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
