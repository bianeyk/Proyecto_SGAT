using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

public sealed class CambiosGarantiasRepository(ApplicationDbContext context) : ICambiosGarantiasRepository
{
    public Task<GarantiaProveedor?> CargarProveedorAsync(int id, CancellationToken cancellationToken = default)
        => context.GarantiasProveedor.FindAsync([id], cancellationToken).AsTask();

    public Task<GarantiaCliente?> CargarClienteAsync(int id, CancellationToken cancellationToken = default)
        => context.GarantiasCliente.FindAsync([id], cancellationToken).AsTask();

    public Task<OrdenServicio?> CargarOrdenAsync(int id, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.Include(o => o.Equipo)
            .SingleOrDefaultAsync(o => o.IdOrdenServicio == id, cancellationToken);

    public Task<Equipo?> CargarEquipoAsync(int id, CancellationToken cancellationToken = default)
        => context.Equipos.FindAsync([id], cancellationToken).AsTask();

    public Task<SolicitudGarantia?> CargarSolicitudAsync(int id, CancellationToken cancellationToken = default)
        => context.SolicitudesGarantia.Include(s => s.Equipo)
            .SingleOrDefaultAsync(s => s.IdSolicitudGarantia == id, cancellationToken);

    public Task<bool> TieneSolicitudAbiertaAsync(int idGarantia, CancellationToken cancellationToken = default)
        => context.SolicitudesGarantia.AsNoTracking().AnyAsync(s => s.IdGarantiaCliente == idGarantia
            && s.Estado != EstadoSolicitudGarantiaEnum.CERRADA, cancellationToken);

    // Dos clientes pueden traer documentos distintos con el mismo número, si no son del mismo tipo.
    public Task<bool> SoporteUsadoAsync(
        SolicitudGarantia solicitud, string referencia, CancellationToken cancellationToken = default)
        => context.SolicitudesGarantia.AsNoTracking().AnyAsync(s => s.ReferenciaSoporte != null
            && s.ReferenciaSoporte.ToUpper().Replace(" ", "").Replace("-", "").Replace(".", "").Replace("/", "").Replace("_", "").Replace("#", "") == referencia
            && (s.TipoSoporte == solicitud.TipoSoporte || s.IdCliente == solicitud.IdCliente)
            && s.IdSolicitudGarantia != solicitud.IdSolicitudGarantia
            && (s.Decision != CoberturaGarantiaEnum.RECHAZADA || s.IdGarantiaCliente != null), cancellationToken);

    public async Task<bool> DocumentoDeSgatAsync(string referencia, CancellationToken cancellationToken = default)
        => await context.Facturas.AsNoTracking().AnyAsync(f =>
                f.NumeroFactura.Replace("-", "").Replace(" ", "") == referencia
                || f.NumeroFacturaFactus!.Replace("-", "").Replace(" ", "") == referencia
                || f.CufeFactus == referencia, cancellationToken)
            || await context.OrdenesServicio.AsNoTracking().AnyAsync(o =>
                o.Codigo.Replace("-", "").Replace(" ", "") == referencia, cancellationToken);

    public Task<bool> EsTecnicoActivoAsync(string idUsuario, CancellationToken cancellationToken = default)
        => context.TecnicosActivos().AnyAsync(u => u.Id == idUsuario, cancellationToken);

    public Task<string?> NombreUsuarioAsync(string idUsuario, CancellationToken cancellationToken = default)
        => context.Users.AsNoTracking().Where(u => u.Id == idUsuario)
            .Select(u => (string?)u.NombreCompleto).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> EquipoSinOtraAtencionAsync(
        int idEquipo, int idSolicitud, CancellationToken cancellationToken = default)
        => !await context.OrdenesServicio.AsNoTracking().SinEntregar()
                .AnyAsync(o => o.IdEquipo == idEquipo, cancellationToken)
            && !await context.SolicitudesGarantia.AsNoTracking().AnyAsync(s => s.IdEquipo == idEquipo
                && s.IdSolicitudGarantia != idSolicitud && s.FechaEntrega == null, cancellationToken);

    public Task<OrdenServicio?> BuscarOrdenAsync(string codigo, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.AsNoTracking().Include(o => o.DiagnosticoTecnico)
            .SingleOrDefaultAsync(o => o.Codigo == codigo, cancellationToken);

    public Task<bool> OrdenVinculadaAsync(int idOrden, CancellationToken cancellationToken = default)
        => context.SolicitudesGarantia.AsNoTracking().AnyAsync(s => s.IdOrdenServicio == idOrden, cancellationToken);

    public Task<bool> OrdenConCobrosAsync(int idOrden, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.AsNoTracking().AnyAsync(o => o.IdOrdenServicio == idOrden
            && (o.ValorCredito != null || o.PagosCartera.Any()
                || o.Facturas.Any(f => f.Estado != EstadoFacturaEnum.ANULADA)), cancellationToken);

    public Task<VinculosSolicitudDto> ConsultarVinculosAsync(int idSolicitud, CancellationToken cancellationToken = default)
        => context.SolicitudesGarantia.AsNoTracking().Where(s => s.IdSolicitudGarantia == idSolicitud)
            .Select(s => new VinculosSolicitudDto(
                s.OrdenServicio == null || s.OrdenServicio.EstadoOrden == EstadoOrden.Finalizado
                    || s.OrdenServicio.EstadoOrden == EstadoOrden.NoReparable
                    || s.OrdenServicio.IdEstadoServicio == EstadosServicioSistema.Cancelado,
                s.OrdenServicio == null || s.OrdenServicio.FechaEntrega != null,
                s.OrdenServicio == null || s.OrdenServicio.FechaCierreAdministrativo != null,
                context.GarantiasProveedor.Where(g => g.IdSolicitudGarantia == idSolicitud).Any(ReclamosProveedor.Abierto),
                context.GarantiasProveedor.Where(g => g.IdSolicitudGarantia == idSolicitud
                    && g.Estado != EstadoGarantiaProveedorEnum.ANULADA)
                    .OrderByDescending(g => g.IdGarantiaProveedor).Select(g => g.DestinoFisico).FirstOrDefault()))
            .SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> UnidadesDeReclamosAsync(
        IReadOnlyCollection<int> reclamos, CancellationToken cancellationToken = default)
        => await context.GarantiasProveedor.AsNoTracking().Where(g => reclamos.Contains(g.IdGarantiaProveedor))
            .Select(g => g.IdLoteProducto).ToListAsync(cancellationToken);

    public Task<bool> EsReemplazoDeOtroReclamoAsync(int idLoteProducto, int idReclamo, CancellationToken cancellationToken = default)
        => context.GarantiasProveedor.AsNoTracking().AnyAsync(g => g.IdLoteProductoReemplazo == idLoteProducto
            && g.IdGarantiaProveedor != idReclamo, cancellationToken);

    public async Task<bool> SalioEnOrdenAsync(int idLoteProducto, CancellationToken cancellationToken = default)
        => await context.MovimientosInventario.AsNoTracking()
            .Where(m => m.IdLoteProducto == idLoteProducto && (m.Tipo == TipoMovimientoEnum.VENTA
                || m.Tipo == TipoMovimientoEnum.CONSUMO_SERVICIO || m.Tipo == TipoMovimientoEnum.SALIDA_REEMPLAZO_CLIENTE))
            .OrderByDescending(m => m.IdMovimientoInventario).Select(m => (TipoMovimientoEnum?)m.Tipo)
            .FirstOrDefaultAsync(cancellationToken) == TipoMovimientoEnum.CONSUMO_SERVICIO;

    public Task<OperacionGarantiaRegistrada?> BuscarOperacionAsync(string clave, CancellationToken cancellationToken = default)
        => context.Auditorias.AsNoTracking().Where(a => a.Modulo == "Garantias" && a.Observacion == clave)
            .Select(a => new OperacionGarantiaRegistrada(a.RegistroId, a.ValoresNuevos)).SingleOrDefaultAsync(cancellationToken);

    public Task<int?> ObtenerEquipoOriginalAsync(int idOrden, CancellationToken cancellationToken = default)
        => context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden)
            .Select(o => o.IdEquipo).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EquipoCorrespondeAsync(int idEquipo, int idCliente, CancellationToken cancellationToken = default)
        => context.Equipos.AsNoTracking().AnyAsync(e => e.IdEquipo == idEquipo && e.IdCliente == idCliente, cancellationToken);

    public void Agregar(GarantiaProveedor garantia) => context.GarantiasProveedor.Add(garantia);
    public void Agregar(GarantiaCliente garantia) => context.GarantiasCliente.Add(garantia);
    public void Agregar(SolicitudGarantia solicitud) => context.SolicitudesGarantia.Add(solicitud);
    public void Agregar(MovimientoInventario movimiento) => context.MovimientosInventario.Add(movimiento);
    public void Agregar(Auditoria auditoria) => context.Auditorias.Add(auditoria);

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Los cambios de garantías requieren una transacción activa.");

        return context.SaveChangesAsync(cancellationToken);
    }
}
