using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Garantias;
using SGAT.Application.DTOs.Paginacion;
using SGAT.Domain.Constants;
using SGAT.Domain.Entities;
using SGAT.Infrastructure.Data;
using SGAT.SGAT.Domain.Enums;

namespace SGAT.Infrastructure.Repositories;

// Lecturas de las reclamaciones. GarantiasRepository las expone.
internal static class SolicitudesGarantiaConsultas
{
    internal static IQueryable<ApplicationUser> TecnicosActivos(this ApplicationDbContext context)
        => context.Users.AsNoTracking().Where(u => u.Activo && context.UserRoles.Any(ur => ur.UserId == u.Id
            && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RolesSistema.Tecnico)));

    internal static Task<PagedResult<SolicitudGarantiaResumenDto>> BuscarAsync(
        ApplicationDbContext context, FiltroSolicitudesGarantiaDto filtro, CancellationToken cancellationToken)
    {
        var consulta = FiltrarFechas(Filtrar(context.SolicitudesGarantia.AsNoTracking(), filtro), filtro)
            .OrderByDescending(s => s.IdSolicitudGarantia)
            .Select(s => new SolicitudGarantiaResumenDto
            {
                IdSolicitudGarantia = s.IdSolicitudGarantia, Codigo = s.Codigo, IdGarantiaCliente = s.IdGarantiaCliente,
                Cliente = s.FacturaDetalle.Factura.Cliente.Nombre,
                Concepto = s.GarantiaCliente != null && s.GarantiaCliente.LoteProducto != null
                    && s.FacturaDetalle.IdLoteProducto != s.GarantiaCliente.IdLoteProducto
                    ? s.GarantiaCliente.LoteProducto.Producto.Nombre : s.FacturaDetalle.Descripcion,
                Equipo = s.Equipo == null ? null : s.Equipo.Marca.Nombre + " " + s.Equipo.Modelo + " / " + s.Equipo.Serial,
                Tecnico = s.Tecnico == null ? null : s.Tecnico.NombreCompleto, Estado = s.Estado, Decision = s.Decision,
                FechaRecepcion = s.FechaRecepcion, FechaEntrega = s.FechaEntrega, FechaCierre = s.FechaCierre
            });
        return PaginacionGarantias.ObtenerAsync(consulta, filtro.Pagina, cancellationToken);
    }

    private static IQueryable<SolicitudGarantia> Filtrar(
        IQueryable<SolicitudGarantia> consulta, FiltroSolicitudesGarantiaDto filtro)
    {
        if (filtro.IdGarantiaCliente is int garantia)
            consulta = consulta.Where(s => s.IdGarantiaCliente == garantia);
        if (!string.IsNullOrWhiteSpace(filtro.Codigo))
            consulta = consulta.Where(s => s.Codigo.StartsWith(filtro.Codigo));
        if (!string.IsNullOrWhiteSpace(filtro.Cliente))
            consulta = consulta.Where(s => s.FacturaDetalle.Factura.Cliente.Nombre.StartsWith(filtro.Cliente));
        if (filtro.IdFactura is int factura)
            consulta = consulta.Where(s => s.FacturaDetalle.IdFactura == factura);
        if (!string.IsNullOrWhiteSpace(filtro.Serial))
            consulta = consulta.Where(s => (s.Equipo != null && s.Equipo.Serial == filtro.Serial)
                || (s.GarantiaCliente != null && s.GarantiaCliente.LoteProducto != null && s.GarantiaCliente.LoteProducto.Serial == filtro.Serial)
                || (s.GarantiaCliente == null && s.FacturaDetalle.LoteProducto != null && s.FacturaDetalle.LoteProducto.Serial == filtro.Serial));
        return consulta;
    }

    private static IQueryable<SolicitudGarantia> FiltrarFechas(
        IQueryable<SolicitudGarantia> consulta, FiltroSolicitudesGarantiaDto filtro)
    {
        if (filtro.Estado is { } estado)
            consulta = consulta.Where(s => s.Estado == estado);
        if (!string.IsNullOrWhiteSpace(filtro.IdTecnico))
            consulta = consulta.Where(s => s.IdTecnico == filtro.IdTecnico);
        if (filtro.Desde is DateTime desde)
            consulta = consulta.Where(s => s.FechaRecepcion >= desde);
        if (filtro.HastaExclusiva is DateTime hasta)
            consulta = consulta.Where(s => s.FechaRecepcion < hasta);
        return consulta;
    }

    internal static Task<SolicitudGarantiaDetalleDto?> ObtenerAsync(
        ApplicationDbContext context, int id, CancellationToken cancellationToken)
        => context.SolicitudesGarantia.AsNoTracking().Where(s => s.IdSolicitudGarantia == id)
            .Select(s => new SolicitudGarantiaDetalleDto
            {
                Resumen = new SolicitudGarantiaResumenDto
                {
                    IdSolicitudGarantia = s.IdSolicitudGarantia, Codigo = s.Codigo, IdGarantiaCliente = s.IdGarantiaCliente,
                    Cliente = s.FacturaDetalle.Factura.Cliente.Nombre,
                    Concepto = s.GarantiaCliente != null && s.GarantiaCliente.LoteProducto != null
                    && s.FacturaDetalle.IdLoteProducto != s.GarantiaCliente.IdLoteProducto
                    ? s.GarantiaCliente.LoteProducto.Producto.Nombre : s.FacturaDetalle.Descripcion,
                    Equipo = s.Equipo == null ? null : s.Equipo.Marca.Nombre + " " + s.Equipo.Modelo + " / " + s.Equipo.Serial,
                    Tecnico = s.Tecnico == null ? null : s.Tecnico.NombreCompleto, Estado = s.Estado, Decision = s.Decision,
                    FechaRecepcion = s.FechaRecepcion, FechaEntrega = s.FechaEntrega, FechaCierre = s.FechaCierre
                },
                IdEquipo = s.IdEquipo, IdOrdenServicio = s.IdOrdenServicio,
                CodigoOrden = s.OrdenServicio == null ? null : s.OrdenServicio.Codigo,
                IdFactura = s.FacturaDetalle.IdFactura, IdFacturaDetalle = s.IdFacturaDetalle,
                NumeroFactura = s.FacturaDetalle.Factura.NumeroFactura,
                TipoFacturado = s.GarantiaCliente != null && s.GarantiaCliente.IdLoteProducto != null ? "PRODUCTO" : s.FacturaDetalle.Tipo,
                IdLoteProducto = s.GarantiaCliente != null ? s.GarantiaCliente.IdLoteProducto : s.FacturaDetalle.IdLoteProducto,
                Serial = s.GarantiaCliente != null
                    ? s.GarantiaCliente.LoteProducto == null ? null : s.GarantiaCliente.LoteProducto.Serial
                    : s.FacturaDetalle.LoteProducto == null ? null : s.FacturaDetalle.LoteProducto.Serial,
                FallaReportada = s.FallaReportada, EstadoFisico = s.EstadoFisico, Accesorios = s.Accesorios,
                RecibidaPor = s.UsuarioRecibe.NombreCompleto == "" ? s.UsuarioRecibe.UserName! : s.UsuarioRecibe.NombreCompleto,
                IdTecnico = s.IdTecnico, FechaAsignacion = s.FechaAsignacion,
                Causa = s.Causa, Hallazgos = s.Hallazgos, Recomendacion = s.Recomendacion,
                DiagnosticadaPor = s.UsuarioDiagnostico == null ? null : s.UsuarioDiagnostico.NombreCompleto,
                FechaDiagnostico = s.FechaDiagnostico, MotivoDecision = s.MotivoDecision,
                DecididaPor = s.UsuarioDecision == null ? null
                    : s.UsuarioDecision.NombreCompleto == "" ? s.UsuarioDecision.UserName! : s.UsuarioDecision.NombreCompleto,
                FechaDecision = s.FechaDecision, FechaInicioSuspension = s.FechaInicioSuspension,
                FechaFinSuspension = s.FechaFinSuspension,
                Costos = new CostosAtencionGarantiaDto(s.CostoManoObraInterna, s.CostoServicioExterno, s.OtrosCostos),
                Version = s.Version
            }).SingleOrDefaultAsync(cancellationToken);

    internal static Task<AvanceOrdenGarantiaDto?> AvanceOrdenAsync(
        ApplicationDbContext context, int idOrden, CancellationToken cancellationToken)
        => context.OrdenesServicio.AsNoTracking().Where(o => o.IdOrdenServicio == idOrden)
            .Select(o => new AvanceOrdenGarantiaDto(
                o.EstadoServicio.Nombre, o.EstadoOrden,
                o.DiagnosticoTecnico == null ? null : o.DiagnosticoTecnico.Tecnico.NombreCompleto,
                o.DiagnosticoTecnico != null && o.DiagnosticoTecnico.RequiereRepuestos,
                o.DiagnosticoTecnico == null ? null : o.DiagnosticoTecnico.DiagnosticoDetallado,
                o.DiagnosticoTecnico == null ? null : o.DiagnosticoTecnico.SolucionAplicada,
                o.FechaIngreso, o.FechaCierre, o.FechaEntrega,
                o.HistorialesServicio.OrderByDescending(h => h.IdHistorialServicio).Take(50)
                    .Select(h => new PasoOrdenGarantiaDto(h.CreatedAt, h.EstadoOrden, h.EstadoServicio.Nombre,
                        h.Usuario.NombreCompleto == "" ? h.Usuario.UserName! : h.Usuario.NombreCompleto)).ToList()))
            .SingleOrDefaultAsync(cancellationToken);

    // El administrador inicial no tiene nombre: se muestra su usuario, para no perder la autoría.
    // La historia de cada reclamación vive en Auditorias, con un texto legible en "Evento" y "Detalle".
    internal static async Task<IReadOnlyList<EventoGarantiaDto>> EventosAsync(
        ApplicationDbContext context, string tabla, int id, CancellationToken cancellationToken)
    {
        var registros = await context.Auditorias.AsNoTracking()
            .Where(a => a.Tabla == tabla && a.Modulo == "Garantias" && a.RegistroId == id)
            .OrderByDescending(a => a.IdAuditoria)
            .Select(a => new { a.CreatedAt, a.ValoresNuevos, a.Observacion, Usuario = a.Usuario.NombreCompleto == "" ? a.Usuario.UserName! : a.Usuario.NombreCompleto })
            .ToListAsync(cancellationToken);
        return registros.Select(r =>
        {
            using var datos = JsonDocument.Parse(r.ValoresNuevos ?? "{}");
            return new EventoGarantiaDto(r.CreatedAt, Texto(datos, "Evento") ?? Legible(r.Observacion), r.Usuario, Texto(datos, "Detalle"));
        }).ToList();
    }

    // Los registros antiguos no guardaban el evento. Los que llevan dos puntos son claves de reintento.
    private static string Legible(string? operacion) => operacion is null || operacion.Contains(':') ? "Cambio" : operacion;

    private static string? Texto(JsonDocument datos, string propiedad)
        => datos.RootElement.TryGetProperty(propiedad, out var valor) ? valor.GetString() : null;

    internal static async Task<IReadOnlyList<TecnicoGarantiaDto>> TecnicosAsync(
        ApplicationDbContext context, CancellationToken cancellationToken)
        => await context.TecnicosActivos().OrderBy(u => u.NombreCompleto)
            .Select(u => new TecnicoGarantiaDto(u.Id, u.NombreCompleto)).ToListAsync(cancellationToken);
}
