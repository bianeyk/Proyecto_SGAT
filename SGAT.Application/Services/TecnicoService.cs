
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SGAT.Application.DTOs.OrdenServicio;
using SGAT.Application.DTOs.Tecnico;
using SGAT.Application.Interfaces.Repositories;
using SGAT.Application.Interfaces.Services;
using SGAT.Application.Interfaces.Transactions;
using SGAT.Domain.Constants;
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
    public partial class TecnicoService : ITecnicoService
    {
        private const int EstadoRecibidoId = EstadosServicioSistema.Recibido;
        private const int EstadoDiagnosticoId = EstadosServicioSistema.Diagnostico;
        private const int LongitudMaximaFalla = 500;
        private const int LongitudMaximaNota = 1000;
        private const string DiagnosticoInicial = "Inicio de diagnóstico técnico.";
        private const string NotaInicial = "Diagnóstico técnico iniciado.";
        private const string NotaDiagnostico = "Diagnóstico actualizado:";

        private readonly ITecnicoRepository _tecnicoRepo;
        private readonly IFechaServidorService _fechaServidor;
        private readonly ITransactionManager _transacciones;
        private readonly IAppLockManager _bloqueos;
        private readonly IRepuestosOrden _repuestos;
        private readonly IServicioRepository _servicios;
        private readonly IPoliticaGarantia _politica;
        private readonly ILogger<TecnicoService> _logger;

        public TecnicoService(
            ITecnicoRepository tecnicoRepo,
            IFechaServidorService fechaServidor,
            ITransactionManager transacciones,
            IAppLockManager bloqueos,
            IRepuestosOrden repuestos,
            IServicioRepository servicios,
            IPoliticaGarantia politica,
            ILogger<TecnicoService> logger)
        {
            _tecnicoRepo = tecnicoRepo;
            _fechaServidor = fechaServidor;
            _transacciones = transacciones;
            _bloqueos = bloqueos;
            _repuestos = repuestos;
            _servicios = servicios;
            _politica = politica;
            _logger = logger;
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

                Dispositivo = o.Equipo?.CategoriaDispositivo?.Nombre
                    ?? o.Equipo?.Descripcion
                    ?? ProductoCubierto(o)?.Nombre
                    ?? "Sin especificar",

                Marca = o.Equipo?.Marca?.Nombre
                    ?? ProductoCubierto(o)?.Marca?.Nombre
                    ?? "Genérica",

                Modelo = o.Equipo?.Modelo ?? "N/A",

                FallaReportada = o.DiagnosticoTecnico?.FallaReportada
                    ?? o.Diagnostico
                    ?? o.Observaciones,

                Estado = ObtenerNombreEstado(o),
                EstadoValor = o.IdEstadoServicio,
                Progreso = o.EstadoOrden,
                FechaIngreso = o.FechaIngreso,
                DiagnosticoIniciado = o.DiagnosticoTecnico is not null,
                DisponibleParaTomar = PuedeAutoasignarse(o),
                ResultadosPermitidos = EstadoAtencion.ResultadosPermitidos(o.EstadoOrden)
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
                .FacturaDetalle?.Factura.Cliente
                ?? orden.Equipo?.Cliente;

            var producto = EsGarantiaSinEquipo(orden)
                ? ProductoCubierto(orden)
                : null;

            var intervencion = await _tecnicoRepo
                .ConsultarIntervencionAsync(id, NotaInicial, cancellationToken);

            var impedimentoReevaluar = ImpedimentoReevaluar(orden, intervencion);

            return new DetalleOrdenTecnicoDto
            {
                Id = orden.IdOrdenServicio,
                Version = Convert.ToBase64String(orden.Version),
                AdmiteLiberacion = ImpedimentoLiberar(orden, intervencion) is null,
                AdmiteReevaluacion = impedimentoReevaluar is null,
                CostoPorConfirmar = await EstaEnReevaluacionAsync(orden, cancellationToken)
                    ? orden.CostoTotal
                    : null,
                AdmiteCambiarCosto = !intervencion.TieneCobros,
                CostosReevaluados = await ObtenerCostosReevaluadosAsync(
                    id, cancellationToken),
                ImpedimentoReevaluacion = TerminadaSinEntregar(orden) ? impedimentoReevaluar : null,
                NumeroOrden = orden.Codigo,
                Estado = ObtenerNombreEstado(orden),
                EstadoValor = orden.IdEstadoServicio,
                Progreso = orden.EstadoOrden,
                AvancesPermitidos = EstadoAtencion.AvancesPermitidos(orden.EstadoOrden),
                Prioridad = orden.Prioridad.ToString(),
                FechaIngreso = orden.FechaIngreso,
                FechaPrometida = orden.FechaPrometida,
                Observaciones = orden.Observaciones,

                EsGarantiaProducto =
                    EsGarantiaSinEquipo(orden),
                ProductoCubierto = orden.Equipo is null
                    ? null
                    : ProductoCubierto(orden)?.Nombre,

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

                VersionesAnteriores = await ObtenerVersionesAsync(
                    orden, cancellationToken),

                ResultadosAnteriores = await ObtenerResultadosAsync(
                    id, cancellationToken),

                Repuestos = await _repuestos.ConsultarAsync(
                    id, cancellationToken),

                GarantiaDias = orden.GarantiaDias,
                Servicios = await _servicios.DeOrdenAsync(
                    id, cancellationToken),
                ServiciosDisponibles = !EsGarantia(orden) && EsOrdenEditable(orden)
                    ? await _servicios.ActivosAsync(cancellationToken)
                    : [],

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

            if (orden is null || !EsOrdenEditable(orden))
            {
                return false;
            }

            // El técnico toma la orden para sí. Cambiar de responsable
            // exige la reasignación del Gerente, con motivo e historial.
            if (!EsResponsable(orden, actorId) &&
                !PuedeAutoasignarse(orden))
            {
                return false;
            }

            var estadoActual = orden.IdEstadoServicio;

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
                        TecnicoId = actorId,

                        FallaReportada = RecortarFalla(
                            dto.FallaReportada
                            ?? orden.Diagnostico
                            ?? orden.Observaciones),

                        DiagnosticoDetallado = DiagnosticoInicial,

                        FechaInicio = fechaInicio
                    },
                    cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(
                dto.FallaReportada) &&
                dto.FallaReportada != orden.DiagnosticoTecnico.FallaReportada)
            {
                await ConservarVersionAsync(
                    orden, actorId, ahora, cancellationToken);

                orden.DiagnosticoTecnico.FallaReportada =
                    dto.FallaReportada;
            }

            await AplicarProgresoAsync(
                orden,
                EstadoOrden.EnDiagnostico,
                cancellationToken);

            _tecnicoRepo.UpdateOrden(orden);

            await RegistrarSeguimientoAsync(
                orden,
                actorId,
                // Precisar la falla al tomar la orden ya es una anotación del técnico.
                string.IsNullOrWhiteSpace(dto.FallaReportada)
                    ? NotaInicial
                    : $"{NotaInicial} Falla precisada: {dto.FallaReportada}",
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
                orden.DiagnosticoTecnico is null ||
                !EsResponsable(orden, actorId))
            {
                return false;
            }

            // El resultado se registra solo al finalizar.
            if (dto.Progreso is not
                (EstadoOrden.EnDiagnostico or
                 EstadoOrden.EsperandoRepuestos or
                 EstadoOrden.EnReparacion))
            {
                return false;
            }

            if (dto.CostoManoDeObra < 0)
            {
                return false;
            }

            ExigirImporte(dto.CostoManoDeObra);

            ExigirTransicion(orden.EstadoOrden, dto.Progreso,
                EstadoAtencion.AvancesPermitidos(orden.EstadoOrden));

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            var diagnostico = orden.DiagnosticoTecnico;

            var modifica = ModificaDiagnostico(orden, dto);

            // Guardar lo mismo no crea otra versión ni otra nota.
            if (!modifica && dto.Progreso == orden.EstadoOrden)
            {
                return true;
            }

            if (modifica)
            {
                await ConservarVersionAsync(
                    orden, actorId, ahora, cancellationToken);
            }

            diagnostico.DiagnosticoDetallado =
                dto.DiagnosticoDetallado;

            diagnostico.Causa = Opcional(dto.Causa);

            diagnostico.Recomendacion =
                Opcional(dto.Recomendacion);

            diagnostico.RequiereRepuestos =
                dto.RequiereRepuestos;

            diagnostico.RepuestosSugeridos =
                Opcional(dto.RepuestosSugeridos);

            // Los costos de garantías no se modifican
            // desde el módulo Técnico.
            if (!EsGarantia(orden))
            {
                diagnostico.CostoManoDeObra =
                    dto.CostoManoDeObra;

                // En una reevaluación se conserva hasta el nuevo resultado.
                if (!await EstaEnReevaluacionAsync(orden, cancellationToken))
                {
                    diagnostico.CostoTotalEstimado =
                        dto.CostoManoDeObra;
                }
            }

            orden.Diagnostico = dto.DiagnosticoDetallado;

            await AplicarProgresoAsync(
                orden,
                dto.Progreso,
                cancellationToken);

            _tecnicoRepo.UpdateOrden(orden);

            var nota =
                $"{NotaDiagnostico} " +
                $"{dto.DiagnosticoDetallado}. " +
                $"Avance: {dto.Progreso.Texto()}. " +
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
                !EsResponsable(orden, actorId))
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
            CancellationToken cancellationToken = default)
        {
            var guardado = false;

            await EnTransaccionAsync(dto.OrdenId, async () =>
                guardado = await GuardarResultadoAsync(
                    dto, actorId, cancellationToken));

            return guardado;
        }

        private async Task<bool> GuardarResultadoAsync(
            FinalizarReparacionDto dto,
            string actorId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(actorId) ||
                string.IsNullOrWhiteSpace(dto.SolucionAplicada) ||
                !EstadoAtencion.TieneResultado(dto.Resultado) ||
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
                orden.DiagnosticoTecnico is null ||
                !EsResponsable(orden, actorId))
            {
                return false;
            }

            ExigirImporte(dto.CostoFinal);

            if (dto.Version is not null &&
                dto.Version != Convert.ToBase64String(orden.Version))
            {
                throw new InvalidOperationException(OrdenCambio);
            }

            ExigirTransicion(orden.EstadoOrden, dto.Resultado,
                EstadoAtencion.ResultadosPermitidos(orden.EstadoOrden));

            await _repuestos.ExigirSinReservasAsync(
                orden.IdOrdenServicio,
                cancellationToken);

            var ahora = await _fechaServidor
                .ObtenerFechaHoraActualAsync(cancellationToken);

            var nota = NotaResultado(orden.EstadoOrden, dto);

            var cambioCosto = await ConfirmarCostoAsync(
                orden, dto, actorId, ahora, cancellationToken);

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

            await FijarPlazoGarantiaAsync(
                orden,
                dto.Resultado,
                cancellationToken);

            await AplicarProgresoAsync(
                orden,
                dto.Resultado,
                cancellationToken);

            orden.FechaCierre = FechaNoAnterior(
                diagnostico.FechaFinalizacion.Value,
                orden.FechaIngreso);

            _tecnicoRepo.UpdateOrden(orden);

            if (!EsGarantia(orden))
            {
                nota = NotaConCosto(nota, dto.CostoFinal, cambioCosto);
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

        // Solo el técnico responsable diagnostica, anota avances y determina el resultado.
        private static bool EsResponsable(
            OrdenServicio orden,
            string actorId)
        {
            return orden.DiagnosticoTecnico?.TecnicoId ==
                actorId;
        }

        private static bool PuedeAutoasignarse(
            OrdenServicio orden)
        {
            return !EsGarantia(orden) &&
                orden.Equipo is not null &&
                orden.DiagnosticoTecnico is null &&
                orden.IdEstadoServicio == EstadoRecibidoId &&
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

        // Se puede trabajar hasta que exista un resultado técnico,
        // aunque una versión anterior la haya marcado como lista sin registrarlo.
        private static bool EsOrdenEditable(
            OrdenServicio orden)
        {
            if (orden.Equipo is null &&
                !EsGarantia(orden))
            {
                return false;
            }

            return !orden.FechaEntrega.HasValue &&
                !EstadoAtencion.TieneResultado(orden.EstadoOrden) &&
                orden.IdEstadoServicio is not
                    (EstadosServicioSistema.Entregado or
                     EstadosServicioSistema.Cancelado);
        }

        private static void ExigirTransicion(
            EstadoOrden actual,
            EstadoOrden destino,
            IReadOnlyList<EstadoOrden> permitidos)
        {
            if (!permitidos.Contains(destino))
            {
                throw new InvalidOperationException(
                    $"La orden está en \"{actual.Texto()}\" y no puede pasar a \"{destino.Texto()}\".");
            }
        }

        // Si la orden no estaba en reparación, el historial no debe decir que se reparó.
        private static string NotaResultado(
            EstadoOrden actual,
            FinalizarReparacionDto dto)
        {
            if (dto.Resultado == EstadoOrden.NoReparable)
            {
                return $"Resultado: no reparable. Motivo: {dto.SolucionAplicada}.";
            }

            return actual == EstadoOrden.EnReparacion
                ? $"Reparación finalizada. Solución: {dto.SolucionAplicada}."
                : $"Atención finalizada desde el diagnóstico, sin reparación. Conclusión: {dto.SolucionAplicada}.";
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
        // ESTADO DE LA ATENCIÓN
        // ==========================================

        private static string ObtenerNombreEstado(
            OrdenServicio orden)
        {
            return orden.EstadoServicio?.Nombre ?? "Sin estado";
        }

        private async Task AplicarProgresoAsync(
            OrdenServicio orden,
            EstadoOrden progreso,
            CancellationToken cancellationToken)
        {
            var esVigente = await _tecnicoRepo
                .EsAtencionVigenteAsync(orden, cancellationToken);

            EstadoAtencion.AplicarProgreso(orden, progreso, esVigente);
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
            var notaBitacora = nota.Length > LongitudMaximaNota
                ? nota[..LongitudMaximaNota]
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
                    IdEstadoServicio = orden.IdEstadoServicio,
                    EstadoOrden = orden.EstadoOrden,
                    IdUsuario = actorId,
                    Comentario = notaBitacora,
                    CreatedAt = fecha
                },
                cancellationToken);
        }

        // ==========================================
        // COMPATIBILIDAD CON GARANTÍAS
        // ==========================================

        // Un producto instalado en un servicio se evalúa con su equipo completo.
        private static bool EsGarantiaSinEquipo(
            OrdenServicio orden)
        {
            return orden.Equipo is null &&
                orden.TipoAtencion ==
                TipoAtencionOrdenServicioEnum.GARANTIA_PRODUCTO;
        }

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
                    ? garantia.FacturaDetalle?.LoteProducto?.Producto
                        ?? garantia.FacturaDetalle?.Producto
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

                EsInicial = diagnostico.DiagnosticoDetallado
                    == DiagnosticoInicial,

                Causa = diagnostico.Causa,

                Recomendacion = diagnostico.Recomendacion,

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
            // Cada avance se guarda en la bitácora y en el historial. Se muestra el del historial,
            // que trae autor y estado, y de la bitácora solo lo que no esté allí.
            var notasBitacora = orden.Bitacoras
                .Where(b => !orden.HistorialesServicio.Any(h =>
                    h.Comentario == b.Nota &&
                    (h.CreatedAt - b.FechaRegistro).Duration() < TimeSpan.FromSeconds(1)))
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

                    Autor = string.IsNullOrEmpty(h.Usuario?.NombreCompleto)
                        ? h.Usuario?.UserName
                        : h.Usuario.NombreCompleto,

                    FechaRegistro = h.CreatedAt
                });

            return notasBitacora
                .Concat(notasHistorial)
                .OrderByDescending(n => n.FechaRegistro)
                .ThenByDescending(n => n.Id)
                .ToList();
        }
    }
}
