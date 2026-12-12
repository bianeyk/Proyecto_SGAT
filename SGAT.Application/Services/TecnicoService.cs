
using Microsoft.EntityFrameworkCore;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Domain.Entities;
using SGAT.Domain.Enums;
using SGAT.SGAT.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SGAT.Application.Services
{
    public class TecnicoService : ITecnicoService
    {
        private const int EstadoRecibidoId = 1;
        private const int EstadoDiagnosticoId = 2;
        private const int EstadoReparacionId = 3;
        private const int EstadoListoId = 4;
        private const int EstadoEntregadoId = 5;
        private const int EstadoCanceladoId = 6;
        private const int EstadoBodegaId = 7;
        private const int LongitudMaximaFalla = 500;

        private readonly ITecnicoRepository _tecnicoRepo;
        private readonly IFechaServidorService _fechaServidor;

        public TecnicoService(
            ITecnicoRepository tecnicoRepo,
            IFechaServidorService fechaServidor)
        {
            _tecnicoRepo = tecnicoRepo;
            _fechaServidor = fechaServidor;
        }

        // ==========================================
        // CONSULTAS
        // ==========================================

        public async Task<IEnumerable<OrdenTecnicoResumenDto>>
            ObtenerOrdenesAsync(
                int? estadoId = null,
                string? tecnicoId = null,
                bool incluirDisponibles = false,
                CancellationToken cancellationToken = default)
        {
            var ordenes = await _tecnicoRepo.GetOrdenesAsync(
                estadoId,
                tecnicoId,
                incluirDisponibles,
                cancellationToken);

            return ordenes.Select(o => new OrdenTecnicoResumenDto
            {
                Id = o.IdOrdenServicio,
                NumeroOrden = o.Codigo,

                Dispositivo = ProductoCubierto(o)?.Nombre
                    ?? o.Equipo?.CategoriaDispositivo?.Nombre
                    ?? o.Equipo?.Descripcion
                    ?? "Sin especificar",

                Marca = ProductoCubierto(o)?.Marca?.Nombre
                    ?? o.Equipo?.Marca?.Nombre
                    ?? "Genérica",

                Modelo = o.Equipo?.Modelo ?? "N/A",

                FallaReportada = o.DiagnosticoTecnico?.FallaReportada
                    ?? o.Diagnostico
                    ?? o.Observaciones,

                Estado = ObtenerNombreEstado(o),
                EstadoValor = ObtenerEstadoId(o),
                FechaIngreso = o.FechaIngreso,
                DiagnosticoIniciado = o.DiagnosticoTecnico is not null,
                DisponibleParaTomar = PuedeAutoasignarse(o)
            }).ToList();
        }

        public async Task<DetalleOrdenTecnicoDto?>
            ObtenerDetalleOrdenAsync(
                int id,
                string? tecnicoId = null,
                CancellationToken cancellationToken = default)
        {
            var orden = await _tecnicoRepo.GetDetalleOrdenAsync(
                id,
                cancellationToken);

            if (orden is null ||
                !PuedeAcceder(orden, tecnicoId))
            {
                return null;
            }

            var cliente = orden.GarantiaCliente?
                .FacturaDetalle.Factura.Cliente
                ?? orden.Equipo?.Cliente;

            var producto = ProductoCubierto(orden);

            return new DetalleOrdenTecnicoDto
            {
                Id = orden.IdOrdenServicio,
                NumeroOrden = orden.Codigo,
                Estado = ObtenerNombreEstado(orden),
                EstadoValor = ObtenerEstadoId(orden),
                Prioridad = orden.Prioridad.ToString(),
                FechaIngreso = orden.FechaIngreso,
                FechaPrometida = orden.FechaPrometida,
                Observaciones = orden.Observaciones,

                EsGarantiaProducto =
                    orden.TipoAtencion ==
                    TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO,

                CoberturaGarantia =
                    orden.CoberturaGarantia?.ToString(),

                Cliente = new ClienteTecnicoDto
                {
                    Id = cliente?.IdCliente ?? 0,
                    Nombre = cliente?.Nombre ?? "No registrado",
                    NumDoc = cliente?.NumDoc ?? string.Empty,
                    Telefono = cliente?.Telefono ?? string.Empty,
                    Email = cliente?.Email
                },

                Equipo = new EquipoTecnicoDto
                {
                    Id = orden.Equipo?.IdEquipo ?? 0,

                    Categoria = orden.Equipo?
                        .CategoriaDispositivo?.Nombre
                        ?? "Sin categoría",

                    Marca = producto?.Marca?.Nombre
                        ?? orden.Equipo?.Marca?.Nombre
                        ?? "Genérica",

                    Modelo = orden.Equipo?.Modelo
                        ?? producto?.Nombre
                        ?? string.Empty,

                    Serial = orden.Equipo?.Serial
                        ?? SerialVerificado(orden.GarantiaCliente),

                    Descripcion = orden.Equipo?.Descripcion
                },

                DiagnosticoActual =
                    MapearDiagnostico(orden.DiagnosticoTecnico),

                HistorialNotas =
                    ConstruirHistorialUnificado(orden)
            };
        }

        // ==========================================
        // INICIO DE DIAGNÓSTICO
        // ==========================================

        public async Task<bool> IniciarDiagnosticoAsync(
            IniciarDiagnosticoDto dto,
            string actorId,
            string? tecnicoId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(actorId) ||
                string.IsNullOrWhiteSpace(dto.TecnicoId))
            {
                return false;
            }

            var orden = await _tecnicoRepo
                .GetOrdenParaActualizacionAsync(
                    dto.OrdenId,
                    cancellationToken);

            if (orden is null || !EsOrdenEditable(orden))
            {
                return false;
            }

            if (tecnicoId is not null)
            {
                if (tecnicoId != actorId ||
                    tecnicoId != dto.TecnicoId)
                {
                    return false;
                }

                if (!PuedeAcceder(orden, tecnicoId) &&
                    !PuedeAutoasignarse(orden))
                {
                    return false;
                }
            }

            var estadoActual = ObtenerEstadoId(orden);

            if (estadoActual is not
                (EstadoRecibidoId or EstadoDiagnosticoId))
            {
                return false;
            }

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            var fechaInicio = FechaNoAnterior(
                ahora,
                orden.FechaIngreso);

            if (orden.DiagnosticoTecnico is null)
            {
                await _tecnicoRepo.AddDiagnosticoAsync(
                    new DiagnosticoTecnico
                    {
                        OrdenId = orden.IdOrdenServicio,
                        TecnicoId = dto.TecnicoId,

                        FallaReportada = RecortarFalla(
                            dto.FallaReportada
                            ?? orden.Diagnostico
                            ?? orden.Observaciones),

                        DiagnosticoDetallado =
                            "Inicio de diagnóstico técnico.",

                        FechaInicio = fechaInicio
                    },
                    cancellationToken);
            }
            else
            {
                orden.DiagnosticoTecnico.TecnicoId =
                    dto.TecnicoId;

                if (!string.IsNullOrWhiteSpace(
                    dto.FallaReportada))
                {
                    orden.DiagnosticoTecnico.FallaReportada =
                        dto.FallaReportada;
                }
            }

            SincronizarEstado(
                orden,
                EstadoDiagnosticoId);

            _tecnicoRepo.UpdateOrden(orden);

            await RegistrarSeguimientoAsync(
                orden,
                actorId,
                "Diagnóstico técnico iniciado.",
                ahora,
                cancellationToken);

            try
            {
                return await _tecnicoRepo
                    .SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
                when (DatabaseErrorHelper.IsUniqueConstraintViolation(ex))
            {
                // Otro técnico tomó la orden al mismo tiempo.
                return false;
            }
        }

        // ==========================================
        // REGISTRAR DIAGNÓSTICO
        // ==========================================

        public async Task<bool> RegistrarDiagnosticoAsync(
            RegistrarDiagnosticoDto dto,
            string actorId,
            string? tecnicoId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return false;
            }

            var orden = await _tecnicoRepo
                .GetOrdenParaActualizacionAsync(
                    dto.OrdenId,
                    cancellationToken);

            if (orden is null ||
                !EsOrdenEditable(orden) ||
                !PuedeAcceder(orden, tecnicoId) ||
                orden.DiagnosticoTecnico is null)
            {
                return false;
            }

            if (dto.NuevoEstado is not
                (EstadoDiagnosticoId or
                 EstadoReparacionId or
                 EstadoListoId or
                 EstadoBodegaId))
            {
                return false;
            }

            if (dto.CostoManoDeObra < 0)
            {
                return false;
            }

            var nombreEstado = await _tecnicoRepo
                .GetNombreEstadoAsync(
                    dto.NuevoEstado,
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(nombreEstado))
            {
                return false;
            }

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            var diagnostico = orden.DiagnosticoTecnico;

            diagnostico.DiagnosticoDetallado =
                dto.DiagnosticoDetallado;

            diagnostico.RequiereRepuestos =
                dto.RequiereRepuestos;

            diagnostico.RepuestosSugeridos =
                dto.RepuestosSugeridos;

            // Los costos de garantías no se modifican
            // desde el módulo Técnico.
            if (!EsGarantia(orden))
            {
                diagnostico.CostoManoDeObra =
                    dto.CostoManoDeObra;

                diagnostico.CostoTotalEstimado =
                    dto.CostoManoDeObra;
            }

            orden.Diagnostico = dto.DiagnosticoDetallado;

            SincronizarEstado(
                orden,
                dto.NuevoEstado);

            if (dto.NuevoEstado == EstadoListoId)
            {
                orden.FechaCierre = FechaNoAnterior(
                    ahora,
                    orden.FechaIngreso);
            }

            _tecnicoRepo.UpdateOrden(orden);

            var nota =
                $"Diagnóstico actualizado: " +
                $"{dto.DiagnosticoDetallado}. " +
                $"Nuevo estado: {nombreEstado}. " +
                $"Requiere repuestos: " +
                $"{(dto.RequiereRepuestos ? "Sí" : "No")}.";

            await RegistrarSeguimientoAsync(
                orden,
                actorId,
                nota,
                ahora,
                cancellationToken);

            return await _tecnicoRepo
                .SaveChangesAsync(cancellationToken);
        }

        // ==========================================
        // BITÁCORA TÉCNICA
        // ==========================================

        public async Task<bool> AgregarNotaBitacoraAsync(
            AgregarNotaBitacoraDto dto,
            string actorId,
            string? tecnicoId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(actorId) ||
                string.IsNullOrWhiteSpace(dto.Nota))
            {
                return false;
            }

            var orden = await _tecnicoRepo
                .GetOrdenParaActualizacionAsync(
                    dto.OrdenId,
                    cancellationToken);

            if (orden is null ||
                !EsOrdenEditable(orden) ||
                !PuedeAcceder(orden, tecnicoId))
            {
                return false;
            }

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            // Fuerza la comprobación de rowversion
            // de la orden durante SaveChangesAsync.
            _tecnicoRepo.UpdateOrden(orden);

            await RegistrarSeguimientoAsync(
                orden,
                actorId,
                dto.Nota,
                ahora,
                cancellationToken);

            return await _tecnicoRepo
                .SaveChangesAsync(cancellationToken);
        }

        // ==========================================
        // FINALIZAR REPARACIÓN
        // ==========================================

        public async Task<bool> FinalizarReparacionAsync(
            FinalizarReparacionDto dto,
            string actorId,
            string? tecnicoId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(actorId) ||
                string.IsNullOrWhiteSpace(dto.SolucionAplicada) ||
                dto.CostoFinal < 0)
            {
                return false;
            }

            var orden = await _tecnicoRepo
                .GetOrdenParaActualizacionAsync(
                    dto.OrdenId,
                    cancellationToken);

            if (orden is null ||
                !EsOrdenEditable(orden) ||
                !PuedeAcceder(orden, tecnicoId) ||
                orden.DiagnosticoTecnico is null)
            {
                return false;
            }

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            var diagnostico = orden.DiagnosticoTecnico;

            diagnostico.SolucionAplicada =
                dto.SolucionAplicada;

            diagnostico.FechaFinalizacion =
                FechaNoAnterior(
                    ahora,
                    diagnostico.FechaInicio);

            if (!EsGarantia(orden))
            {
                diagnostico.CostoTotalEstimado =
                    dto.CostoFinal;

                orden.CostoTotal =
                    dto.CostoFinal;
            }

            SincronizarEstado(
                orden,
                EstadoListoId);

            orden.FechaCierre = FechaNoAnterior(
                diagnostico.FechaFinalizacion.Value,
                orden.FechaIngreso);

            _tecnicoRepo.UpdateOrden(orden);

            var nota =
                $"Reparación finalizada. " +
                $"Solución: {dto.SolucionAplicada}.";

            if (!EsGarantia(orden))
            {
                nota += $" Costo total: {dto.CostoFinal:N2}.";
            }

            await RegistrarSeguimientoAsync(
                orden,
                actorId,
                nota,
                ahora,
                cancellationToken);

            return await _tecnicoRepo
                .SaveChangesAsync(cancellationToken);
        }

        // ==========================================
        // SEGURIDAD Y VALIDACIONES
        // ==========================================

        private static bool PuedeAcceder(
            OrdenServicio orden,
            string? tecnicoId)
        {
            return tecnicoId is null ||
                orden.DiagnosticoTecnico?.TecnicoId ==
                tecnicoId;
        }

        private static bool PuedeAutoasignarse(
            OrdenServicio orden)
        {
            return !EsGarantia(orden) &&
                orden.Equipo is not null &&
                orden.DiagnosticoTecnico is null &&
                ObtenerEstadoId(orden) == EstadoRecibidoId &&
                !orden.FechaCierre.HasValue &&
                !orden.FechaEntrega.HasValue;
        }

        private static bool EsGarantia(
            OrdenServicio orden)
        {
            return orden.IdGarantiaCliente.HasValue ||
                orden.TipoAtencion is
                    TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO
                    or TipoAtencionOrdenServicioEnum.GARANTIA_SERVICIO;
        }

        private static bool EsOrdenEditable(
            OrdenServicio orden)
        {
            if (orden.FechaEntrega.HasValue ||
                orden.FechaCierre.HasValue)
            {
                return false;
            }

            if (orden.Equipo is null &&
                !EsGarantia(orden))
            {
                return false;
            }

            var estado = ObtenerEstadoId(orden);

            return estado is
                EstadoRecibidoId or
                EstadoDiagnosticoId or
                EstadoReparacionId or
                EstadoBodegaId;
        }

        private static string? RecortarFalla(string? falla)
        {
            return falla?.Length > LongitudMaximaFalla
                ? falla[..LongitudMaximaFalla]
                : falla;
        }

        private static DateTime FechaNoAnterior(
            DateTime fecha,
            DateTime limite)
        {
            return fecha < limite
                ? limite
                : fecha;
        }

        // ==========================================
        // COMPATIBILIDAD TEMPORAL DE ESTADOS
        // ==========================================

        private static bool UsaEstadoOrden(
            OrdenServicio orden)
        {
            return orden.IdGarantiaCliente.HasValue ||
                orden.Equipo is null;
        }

        private static int ObtenerEstadoId(
            OrdenServicio orden)
        {
            return UsaEstadoOrden(orden)
                ? orden.IdEstadoServicio
                : orden.Equipo!.IdEstadoServicio;
        }

        private static string ObtenerNombreEstado(
            OrdenServicio orden)
        {
            return UsaEstadoOrden(orden)
                ? orden.EstadoServicio?.Nombre ?? "Sin estado"
                : orden.Equipo?.EstadoServicio?.Nombre
                    ?? "Sin estado";
        }

        private static void SincronizarEstado(
            OrdenServicio orden,
            int estadoId)
        {
            var estadoOrden = estadoId switch
            {
                EstadoRecibidoId =>
                    EstadoOrden.PendienteRevision,

                EstadoDiagnosticoId =>
                    EstadoOrden.EnDiagnostico,

                EstadoReparacionId =>
                    EstadoOrden.EnReparacion,

                EstadoBodegaId =>
                    EstadoOrden.EsperandoRepuestos,

                EstadoListoId =>
                    EstadoOrden.Finalizado,

                _ => throw new InvalidOperationException(
                    "Estado técnico no permitido.")
            };

            orden.EstadoOrden = estadoOrden;
            orden.IdEstadoServicio = estadoId;

            if (orden.Equipo is not null)
            {
                orden.Equipo.IdEstadoServicio = estadoId;
            }
        }

        // ==========================================
        // HISTORIAL Y AUDITORÍA
        // ==========================================

        private async Task RegistrarSeguimientoAsync(
            OrdenServicio orden,
            string actorId,
            string nota,
            DateTime fecha,
            CancellationToken cancellationToken)
        {
            var notaBitacora = nota.Length > 1000
                ? nota[..1000]
                : nota;

            await _tecnicoRepo.AddBitacoraAsync(
                new BitacoraTecnica
                {
                    OrdenId = orden.IdOrdenServicio,
                    Nota = notaBitacora,
                    FechaRegistro = fecha
                },
                cancellationToken);

            await _tecnicoRepo.AddHistorialAsync(
                new HistorialServicio
                {
                    IdOrdenServicio = orden.IdOrdenServicio,
                    IdEstadoServicio = ObtenerEstadoId(orden),
                    IdUsuario = actorId,
                    Comentario = notaBitacora,
                    CreatedAt = fecha
                },
                cancellationToken);
        }

        // ==========================================
        // COMPATIBILIDAD CON GARANTÍAS
        // ==========================================

        private static Producto? ProductoCubierto(
            OrdenServicio orden)
        {
            var garantia = orden.GarantiaCliente;

            if (orden.TipoAtencion !=
                TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO ||
                garantia is null)
            {
                return null;
            }

            return garantia.LoteProducto?.Producto
                ?? (garantia.IdGarantiaClienteAnterior is null
                    ? garantia.FacturaDetalle.LoteProducto?.Producto
                        ?? garantia.FacturaDetalle.Producto
                    : null);
        }

        private static string? SerialVerificado(
            GarantiaCliente? garantia)
        {
            if (garantia?.LoteProducto is
                { EsIndividualizado: true } unidad)
            {
                return unidad.Serial;
            }

            if (garantia is
                {
                    IdLoteProducto: null,
                    IdGarantiaClienteAnterior: null,
                    FacturaDetalle:
                    {
                        Cantidad: 1,
                        LoteProducto:
                        {
                            EsIndividualizado: true
                        } loteFacturado
                    }
                })
            {
                return loteFacturado.Serial;
            }

            return null;
        }

        // ==========================================
        // MAPEO DE DTOs
        // ==========================================

        private static DiagnosticoTecnicoDetalleDto?
            MapearDiagnostico(
                DiagnosticoTecnico? diagnostico)
        {
            if (diagnostico is null)
            {
                return null;
            }

            return new DiagnosticoTecnicoDetalleDto
            {
                Id = diagnostico.Id,

                FallaReportada =
                    diagnostico.FallaReportada,

                DiagnosticoDetallado =
                    diagnostico.DiagnosticoDetallado,

                SolucionAplicada =
                    diagnostico.SolucionAplicada,

                RequiereRepuestos =
                    diagnostico.RequiereRepuestos,

                RepuestosSugeridos =
                    diagnostico.RepuestosSugeridos,

                CostoManoDeObra =
                    diagnostico.CostoManoDeObra,

                CostoTotalEstimado =
                    diagnostico.CostoTotalEstimado,

                FechaInicio =
                    diagnostico.FechaInicio,

                FechaFinalizacion =
                    diagnostico.FechaFinalizacion,

                TecnicoId =
                    diagnostico.TecnicoId,

                TecnicoNombre =
                    diagnostico.Tecnico?.NombreCompleto
                    ?? diagnostico.Tecnico?.UserName
                    ?? "Técnico asignado"
            };
        }

        private static List<BitacoraTecnicaItemDto>
            ConstruirHistorialUnificado(
                OrdenServicio orden)
        {
            var notasBitacora = orden.Bitacoras
                .Select(b => new BitacoraTecnicaItemDto
                {
                    Id = b.Id,
                    Nota = b.Nota,
                    FechaRegistro = b.FechaRegistro
                });

            var notasHistorial = orden.HistorialesServicio
                .Where(h =>
                    !string.IsNullOrWhiteSpace(h.Comentario))
                .Select(h => new BitacoraTecnicaItemDto
                {
                    Id = h.IdHistorialServicio,

                    Nota =
                        $"[{h.EstadoServicio?.Nombre ?? "Estado"}]: " +
                        $"{h.Comentario}",

                    FechaRegistro = h.CreatedAt
                });

            return notasBitacora
                .Concat(notasHistorial)
                .GroupBy(n => n.Nota)
                .Select(g => g
                    .OrderByDescending(x => x.FechaRegistro)
                    .First())
                .OrderByDescending(b => b.FechaRegistro)
                .ToList();
        }
    }
}
