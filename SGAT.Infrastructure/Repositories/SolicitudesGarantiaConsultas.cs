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
            .OrderByDescending(s => s.IdSolicitudGarantia);
        return PaginacionGarantias.ObtenerAsync(Proyectar(consulta).Select(x => x.Resumen), filtro.Pagina, cancellationToken);
    }

    private static IQueryable<SolicitudGarantia> Filtrar(
        IQueryable<SolicitudGarantia> consulta, FiltroSolicitudesGarantiaDto filtro)
    {
        if (filtro.IdGarantiaCliente is int garantia)
            consulta = consulta.Where(s => s.IdGarantiaCliente == garantia);
        if (!string.IsNullOrWhiteSpace(filtro.Codigo))
            consulta = consulta.Where(s => s.Codigo.StartsWith(filtro.Codigo));
        if (!string.IsNullOrWhiteSpace(filtro.Cliente))
            consulta = consulta.Where(s => s.Cliente != null ? s.Cliente.Nombre.StartsWith(filtro.Cliente)
                : s.FacturaDetalle!.Factura.Cliente.Nombre.StartsWith(filtro.Cliente));
        if (filtro.IdFactura is int factura)
            consulta = consulta.Where(s => s.FacturaDetalle!.IdFactura == factura || s.GarantiaCliente!.FacturaDetalle!.IdFactura == factura);
        if (!string.IsNullOrWhiteSpace(filtro.Serial))
            consulta = consulta.Where(s => (s.Equipo != null && s.Equipo.Serial == filtro.Serial)
                || (s.GarantiaCliente != null && s.GarantiaCliente.LoteProducto != null && s.GarantiaCliente.LoteProducto.Serial == filtro.Serial)
                || (s.GarantiaCliente == null && s.FacturaDetalle!.LoteProducto != null && s.FacturaDetalle.LoteProducto.Serial == filtro.Serial));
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

    private static IQueryable<ProyeccionSolicitud> Proyectar(IQueryable<SolicitudGarantia> consulta)
        => consulta.Select(s => new ProyeccionSolicitud
        {
            Solicitud = s,
            Resumen = new SolicitudGarantiaResumenDto
            {
                IdSolicitudGarantia = s.IdSolicitudGarantia, Codigo = s.Codigo, IdGarantiaCliente = s.IdGarantiaCliente,
                Cliente = s.Cliente != null ? s.Cliente.Nombre : s.FacturaDetalle!.Factura.Cliente.Nombre,
                Concepto = s.GarantiaCliente != null && s.GarantiaCliente.LoteProducto != null
                        && s.FacturaDetalle!.IdLoteProducto != s.GarantiaCliente.IdLoteProducto ? s.GarantiaCliente.LoteProducto.Producto.Nombre
                    : s.GarantiaCliente != null && s.GarantiaCliente.OrdenServicioOrigen != null && s.GarantiaCliente.LoteProducto == null
                        && s.GarantiaCliente.NumeroUnidad == null ? "Servicio general de la orden " + s.GarantiaCliente.OrdenServicioOrigen.Codigo
                    : s.FacturaDetalle != null ? s.FacturaDetalle.Descripcion
                    : s.OrdenServicioOrigen != null ? "Trabajo de la orden " + s.OrdenServicioOrigen.Codigo
                    : "Según el documento " + (s.ReferenciaSoporte ?? s.GarantiaCliente!.SolicitudOrigen!.ReferenciaSoporte),
                Equipo = s.Equipo == null ? null : s.Equipo.Marca.Nombre + " " + s.Equipo.Modelo + " / " + s.Equipo.Serial,
                Tecnico = s.Tecnico == null ? null : s.Tecnico.NombreCompleto, Estado = s.Estado, Decision = s.Decision,
                FechaRecepcion = s.FechaRecepcion, FechaEntrega = s.FechaEntrega, FechaCierre = s.FechaCierre
            }
        });

    private sealed class ProyeccionSolicitud
    {
        public required SolicitudGarantia Solicitud { get; init; }
        public required SolicitudGarantiaResumenDto Resumen { get; init; }
    }

    internal static Task<SolicitudGarantiaDetalleDto?> ObtenerAsync(
        ApplicationDbContext context, int id, CancellationToken cancellationToken)
        => Proyectar(context.SolicitudesGarantia.AsNoTracking().Where(s => s.IdSolicitudGarantia == id))
            .Select(x => new { x.Resumen, s = x.Solicitud, Garantia = x.Solicitud.GarantiaCliente })
            .Select(x => new SolicitudGarantiaDetalleDto
            {
                Resumen = x.Resumen,
                IdEquipo = x.s.IdEquipo, IdOrdenServicio = x.s.IdOrdenServicio,
                CodigoOrden = x.s.OrdenServicio == null ? null : x.s.OrdenServicio.Codigo,
                // La factura pudo llegar después de recibir la reclamación: entonces está en la garantía.
                IdFactura = x.s.FacturaDetalle != null ? x.s.FacturaDetalle.IdFactura : (int?)x.Garantia!.FacturaDetalle!.IdFactura,
                IdFacturaDetalle = x.s.IdFacturaDetalle,
                NumeroFactura = x.s.FacturaDetalle != null ? x.s.FacturaDetalle.Factura.NumeroFactura : x.Garantia!.FacturaDetalle!.Factura.NumeroFactura,
                IdOrdenOrigen = x.s.IdOrdenServicioOrigen ?? x.Garantia!.IdOrdenServicioOrigen,
                CodigoOrdenOrigen = x.s.OrdenServicioOrigen != null ? x.s.OrdenServicioOrigen.Codigo : x.Garantia!.OrdenServicioOrigen!.Codigo,
                TipoSoporte = x.s.TipoSoporte, ReferenciaSoporte = x.s.ReferenciaSoporte,
                TipoFacturado = x.Garantia != null && x.Garantia.IdLoteProducto != null ? "PRODUCTO"
                    : x.Garantia != null && x.Garantia.IdOrdenServicioOrigen != null && x.Garantia.NumeroUnidad == null ? "SERVICIO"
                    : x.s.FacturaDetalle != null ? x.s.FacturaDetalle.Tipo
                    : x.s.IdEquipo != null ? "SERVICIO" : "PRODUCTO",
                IdLoteProducto = x.Garantia != null ? x.Garantia.IdLoteProducto : x.s.FacturaDetalle!.IdLoteProducto,
                Serial = x.Garantia != null
                    ? x.Garantia.LoteProducto == null ? null : x.Garantia.LoteProducto.Serial
                    : x.s.FacturaDetalle!.LoteProducto == null ? null : x.s.FacturaDetalle.LoteProducto.Serial,
                FallaReportada = x.s.FallaReportada, EstadoFisico = x.s.EstadoFisico, Accesorios = x.s.Accesorios,
                RecibidaPor = x.s.UsuarioRecibe.NombreCompleto == "" ? x.s.UsuarioRecibe.UserName! : x.s.UsuarioRecibe.NombreCompleto,
                IdTecnico = x.s.IdTecnico, FechaAsignacion = x.s.FechaAsignacion,
                Causa = x.s.Causa, Hallazgos = x.s.Hallazgos, Recomendacion = x.s.Recomendacion,
                DiagnosticadaPor = x.s.UsuarioDiagnostico == null ? null : x.s.UsuarioDiagnostico.NombreCompleto,
                FechaDiagnostico = x.s.FechaDiagnostico, MotivoDecision = x.s.MotivoDecision,
                DecididaPor = x.s.UsuarioDecision == null ? null
                    : x.s.UsuarioDecision.NombreCompleto == "" ? x.s.UsuarioDecision.UserName! : x.s.UsuarioDecision.NombreCompleto,
                FechaDecision = x.s.FechaDecision, FechaInicioSuspension = x.s.FechaInicioSuspension,
                FechaFinSuspension = x.s.FechaFinSuspension,
                Costos = new CostosAtencionGarantiaDto(x.s.CostoManoObraInterna, x.s.CostoServicioExterno, x.s.OtrosCostos),
                Version = x.s.Version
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
