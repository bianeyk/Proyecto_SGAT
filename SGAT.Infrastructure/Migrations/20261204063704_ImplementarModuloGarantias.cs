using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImplementarModuloGarantias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_MovimientoInventario_Tipo",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdLoteProducto",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdProveedor",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_Estado",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_Estado",
                table: "GarantiasCliente");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateSequence(
                name: "SerialLoteProducto",
                schema: "dbo");

            migrationBuilder.AlterColumn<int>(
                name: "IdEquipo",
                table: "OrdenesServicio",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "CoberturaGarantia",
                table: "OrdenesServicio",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoManoObraInterna",
                table: "OrdenesServicio",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoServicioExterno",
                table: "OrdenesServicio",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaDecisionCobertura",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEntrega",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaFinSuspension",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaInicioSuspension",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdGarantiaCliente",
                table: "OrdenesServicio",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioDecisionCobertura",
                table: "OrdenesServicio",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoDecisionCobertura",
                table: "OrdenesServicio",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OtrosCostosGarantia",
                table: "OrdenesServicio",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoAtencion",
                table: "OrdenesServicio",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "OrdenesServicio",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AlterColumn<string>(
                name: "Tipo",
                table: "MovimientosInventario",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoUnitarioAplicado",
                table: "MovimientosInventario",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdFacturaDetalle",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdGarantiaProveedor",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdLoteProducto",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdOperacion",
                table: "MovimientosInventario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdOrdenServicio",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuario",
                table: "MovimientosInventario",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NumeroLinea",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "IdCompraDetalle",
                table: "LotesProducto",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Custodia",
                table: "LotesProducto",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsIndividualizado",
                table: "LotesProducto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "LotesProducto",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Propiedad",
                table: "LotesProducto",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerialFabricante",
                table: "LotesProducto",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "LotesProducto",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<int>(
                name: "Cantidad",
                table: "GarantiasProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoEnvio",
                table: "GarantiasProveedor",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoRetorno",
                table: "GarantiasProveedor",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DestinoFisico",
                table: "GarantiasProveedor",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCierre",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaDestinoEfectivo",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaDeteccion",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRecepcion",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRegistro",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaUltimaModificacion",
                table: "GarantiasProveedor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdGarantiaCliente",
                table: "GarantiasProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdLoteProductoReemplazo",
                table: "GarantiasProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdOrdenServicio",
                table: "GarantiasProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioCierre",
                table: "GarantiasProveedor",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioEnvio",
                table: "GarantiasProveedor",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioRegistro",
                table: "GarantiasProveedor",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JustificacionDeteccionRetrospectiva",
                table: "GarantiasProveedor",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoReclamo",
                table: "GarantiasProveedor",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Origen",
                table: "GarantiasProveedor",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaDocumentoCompensacion",
                table: "GarantiasProveedor",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReferenciaEnvio",
                table: "GarantiasProveedor",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoResolucion",
                table: "GarantiasProveedor",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorRecuperado",
                table: "GarantiasProveedor",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "GarantiasProveedor",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<int>(
                name: "IdGarantiaClienteAnterior",
                table: "GarantiasCliente",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdLoteProducto",
                table: "GarantiasCliente",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdOrdenServicioOrigen",
                table: "GarantiasCliente",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaFinGarantiaProveedor",
                table: "LotesProducto",
                type: "datetime2",
                nullable: true,
                computedColumnSql: "CASE WHEN [IdCompraDetalle] IS NOT NULL AND [GarantiaProveedorDias] > 0 THEN DATEADD(DAY, [GarantiaProveedorDias], [FechaIngreso]) END",
                stored: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldComputedColumnSql: "DATEADD(DAY, [GarantiaProveedorDias], [FechaIngreso])",
                oldStored: false);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesServicio_IdGarantiaCliente",
                table: "OrdenesServicio",
                column: "IdGarantiaCliente");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesServicio_IdUsuarioDecisionCobertura",
                table: "OrdenesServicio",
                column: "IdUsuarioDecisionCobertura");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_Cobertura",
                table: "OrdenesServicio",
                sql: "[CoberturaGarantia] IN ('PENDIENTE','APROBADA','RECHAZADA')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_CostosGarantia",
                table: "OrdenesServicio",
                sql: "[CostoManoObraInterna] >= 0 AND [CostoServicioExterno] >= 0 AND [OtrosCostosGarantia] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_Equipo",
                table: "OrdenesServicio",
                sql: "[IdEquipo] IS NOT NULL OR ([TipoAtencion] IS NOT NULL AND [TipoAtencion] = 'GARANTIA_PRODUCTO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_Suspension",
                table: "OrdenesServicio",
                sql: "[FechaFinSuspension] IS NULL OR ([FechaInicioSuspension] IS NOT NULL AND [FechaFinSuspension] >= [FechaInicioSuspension])");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_TipoAtencion",
                table: "OrdenesServicio",
                sql: "[TipoAtencion] IN ('SERVICIO_NORMAL','GARANTIA_PRODUCTO','GARANTIA_SERVICIO')");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdFacturaDetalle",
                table: "MovimientosInventario",
                column: "IdFacturaDetalle");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdGarantiaProveedor",
                table: "MovimientosInventario",
                column: "IdGarantiaProveedor");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdLoteProducto_CreatedAt_IdMovimientoInventario",
                table: "MovimientosInventario",
                columns: new[] { "IdLoteProducto", "CreatedAt", "IdMovimientoInventario" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdOperacion_NumeroLinea",
                table: "MovimientosInventario",
                columns: new[] { "IdOperacion", "NumeroLinea" },
                unique: true,
                filter: "[IdOperacion] IS NOT NULL AND [NumeroLinea] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdOrdenServicio",
                table: "MovimientosInventario",
                column: "IdOrdenServicio");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdUsuario",
                table: "MovimientosInventario",
                column: "IdUsuario");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoInventario_CostoUnitarioAplicado",
                table: "MovimientosInventario",
                sql: "[CostoUnitarioAplicado] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoInventario_Operacion",
                table: "MovimientosInventario",
                sql: "([IdOperacion] IS NULL AND [NumeroLinea] IS NULL) OR ([IdOperacion] IS NOT NULL AND [NumeroLinea] IS NOT NULL AND [NumeroLinea] > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoInventario_Tipo",
                table: "MovimientosInventario",
                sql: "[Tipo] IN ('COMPRA','VENTA','RESERVA','LIBERACION_RESERVA','INGRESO_PROPIO','CONSUMO_SERVICIO','BLOQUEO_DEFECTO','SALIDA_GARANTIA_PROVEEDOR','ENTRADA_GARANTIA_PROVEEDOR','RECUPERACION_PRODUCTO','SALIDA_REEMPLAZO_CLIENTE','BAJA_PRODUCTO','DEVOLUCION_VENTA','AJUSTE_ENTRADA','AJUSTE_SALIDA')");

            migrationBuilder.CreateIndex(
                name: "IX_LotesProducto_Serial",
                table: "LotesProducto",
                column: "Serial",
                unique: true,
                filter: "[Serial] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LotesProducto_SerialFabricante",
                table: "LotesProducto",
                column: "SerialFabricante");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_Custodia",
                table: "LotesProducto",
                sql: "[Custodia] IN ('LOCAL','CLIENTE','EN_TRANSITO','PROVEEDOR','FUERA_DE_CUSTODIA')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_DisponibilidadIndividualizada",
                table: "LotesProducto",
                sql: "[EsIndividualizado] = 0 OR ([Estado] = 'DISPONIBLE' AND [CantidadDisponible] = 1 AND [Propiedad] = 'DEL_LOCAL' AND [Custodia] = 'LOCAL') OR ([Estado] <> 'DISPONIBLE' AND [CantidadDisponible] = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_Estado",
                table: "LotesProducto",
                sql: "[Estado] IN ('DISPONIBLE','RESERVADO','VENDIDO','CONSUMIDO','DEFECTUOSO','EN_GARANTIA_PROVEEDOR','EN_REVISION','BAJA')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_GarantiaSinCompra",
                table: "LotesProducto",
                sql: "[IdCompraDetalle] IS NOT NULL OR [GarantiaProveedorDias] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_Propiedad",
                table: "LotesProducto",
                sql: "[Propiedad] IN ('DEL_LOCAL','DEL_CLIENTE')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LoteProducto_UnidadIndividualizada",
                table: "LotesProducto",
                sql: "[EsIndividualizado] = 0 OR ([Serial] IS NOT NULL AND LEN(LTRIM(RTRIM([Serial]))) > 0 AND [CantidadInicial] = 1 AND [CantidadDisponible] BETWEEN 0 AND 1 AND [Estado] IS NOT NULL AND [Propiedad] IS NOT NULL AND [Custodia] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdGarantiaCliente",
                table: "GarantiasProveedor",
                column: "IdGarantiaCliente");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdLoteProductoReemplazo",
                table: "GarantiasProveedor",
                column: "IdLoteProductoReemplazo");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdOrdenServicio",
                table: "GarantiasProveedor",
                column: "IdOrdenServicio");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdProveedor_ReferenciaEnvio",
                table: "GarantiasProveedor",
                columns: new[] { "IdProveedor", "ReferenciaEnvio" });

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdUsuarioCierre",
                table: "GarantiasProveedor",
                column: "IdUsuarioCierre");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdUsuarioEnvio",
                table: "GarantiasProveedor",
                column: "IdUsuarioEnvio");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdUsuarioRegistro",
                table: "GarantiasProveedor",
                column: "IdUsuarioRegistro");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_LoteAbierto",
                table: "GarantiasProveedor",
                column: "IdLoteProducto",
                unique: true,
                filter: "[Estado] IN ('PENDIENTE_ENVIO','ENVIADO','EN_PROCESO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_Cantidad",
                table: "GarantiasProveedor",
                sql: "[Cantidad] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_Costos",
                table: "GarantiasProveedor",
                sql: "[CostoEnvio] >= 0 AND [CostoRetorno] >= 0 AND [ValorRecuperado] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_DestinoFisico",
                table: "GarantiasProveedor",
                sql: "[DestinoFisico] IN ('RETORNO_LOCAL','DEVOLUCION_CLIENTE','RETENCION_PROVEEDOR','BAJA_DEFINITIVA')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_Estado",
                table: "GarantiasProveedor",
                sql: "[Estado] IN ('PENDIENTE_ENVIO','ENVIADO','EN_PROCESO','RESUELTO','RECHAZADO','ANULADA')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_LoteReemplazo",
                table: "GarantiasProveedor",
                sql: "[IdLoteProductoReemplazo] <> [IdLoteProducto]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_Origen",
                table: "GarantiasProveedor",
                sql: "[Origen] IN ('BODEGA','CLIENTE')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_TipoResolucion",
                table: "GarantiasProveedor",
                sql: "[TipoResolucion] IN ('CAMBIO_FISICO','REPARACION','NOTA_CREDITO','DEVOLUCION_DINERO','RECHAZO')");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasCliente_IdGarantiaClienteAnterior",
                table: "GarantiasCliente",
                column: "IdGarantiaClienteAnterior",
                unique: true,
                filter: "[IdGarantiaClienteAnterior] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasCliente_IdLoteProducto",
                table: "GarantiasCliente",
                column: "IdLoteProducto");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasCliente_IdOrdenServicioOrigen",
                table: "GarantiasCliente",
                column: "IdOrdenServicioOrigen");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaCliente_Anterior",
                table: "GarantiasCliente",
                sql: "[IdGarantiaClienteAnterior] <> [IdGarantiaCliente]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaCliente_Estado",
                table: "GarantiasCliente",
                sql: "[Estado] IN ('ACTIVA','VENCIDA','ANULADA','PROCESO','SUSTITUIDA')");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasCliente_GarantiasCliente_IdGarantiaClienteAnterior",
                table: "GarantiasCliente",
                column: "IdGarantiaClienteAnterior",
                principalTable: "GarantiasCliente",
                principalColumn: "IdGarantiaCliente");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasCliente_LotesProducto_IdLoteProducto",
                table: "GarantiasCliente",
                column: "IdLoteProducto",
                principalTable: "LotesProducto",
                principalColumn: "IdLoteProducto");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasCliente_OrdenesServicio_IdOrdenServicioOrigen",
                table: "GarantiasCliente",
                column: "IdOrdenServicioOrigen",
                principalTable: "OrdenesServicio",
                principalColumn: "IdOrdenServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioCierre",
                table: "GarantiasProveedor",
                column: "IdUsuarioCierre",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioEnvio",
                table: "GarantiasProveedor",
                column: "IdUsuarioEnvio",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioRegistro",
                table: "GarantiasProveedor",
                column: "IdUsuarioRegistro",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_GarantiasCliente_IdGarantiaCliente",
                table: "GarantiasProveedor",
                column: "IdGarantiaCliente",
                principalTable: "GarantiasCliente",
                principalColumn: "IdGarantiaCliente");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_LotesProducto_IdLoteProductoReemplazo",
                table: "GarantiasProveedor",
                column: "IdLoteProductoReemplazo",
                principalTable: "LotesProducto",
                principalColumn: "IdLoteProducto");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_OrdenesServicio_IdOrdenServicio",
                table: "GarantiasProveedor",
                column: "IdOrdenServicio",
                principalTable: "OrdenesServicio",
                principalColumn: "IdOrdenServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_AspNetUsers_IdUsuario",
                table: "MovimientosInventario",
                column: "IdUsuario",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_FacturaDetalles_IdFacturaDetalle",
                table: "MovimientosInventario",
                column: "IdFacturaDetalle",
                principalTable: "FacturaDetalles",
                principalColumn: "IdFacturaDetalle");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_GarantiasProveedor_IdGarantiaProveedor",
                table: "MovimientosInventario",
                column: "IdGarantiaProveedor",
                principalTable: "GarantiasProveedor",
                principalColumn: "IdGarantiaProveedor");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_LotesProducto_IdLoteProducto",
                table: "MovimientosInventario",
                column: "IdLoteProducto",
                principalTable: "LotesProducto",
                principalColumn: "IdLoteProducto");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_OrdenesServicio_IdOrdenServicio",
                table: "MovimientosInventario",
                column: "IdOrdenServicio",
                principalTable: "OrdenesServicio",
                principalColumn: "IdOrdenServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesServicio_AspNetUsers_IdUsuarioDecisionCobertura",
                table: "OrdenesServicio",
                column: "IdUsuarioDecisionCobertura",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesServicio_GarantiasCliente_IdGarantiaCliente",
                table: "OrdenesServicio",
                column: "IdGarantiaCliente",
                principalTable: "GarantiasCliente",
                principalColumn: "IdGarantiaCliente");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [LotesProducto] WHERE [IdCompraDetalle] IS NULL)
                    THROW 51000, N'No se puede revertir Garantías: existen lotes sin detalle de compra. Se requiere una estrategia de preservación de datos.', 1;

                IF EXISTS (SELECT 1 FROM [OrdenesServicio] WHERE [IdEquipo] IS NULL)
                    THROW 51000, N'No se puede revertir Garantías: existen órdenes sin equipo. Se requiere una estrategia de preservación de datos.', 1;

                IF EXISTS (SELECT 1 FROM [MovimientosInventario] WHERE [Tipo] NOT IN ('COMPRA','VENTA','RESERVA','LIBERACION_RESERVA'))
                    OR EXISTS (SELECT 1 FROM [GarantiasProveedor] WHERE [Estado] NOT IN ('ENVIADO','EN_PROCESO','RESUELTO','RECHAZADO'))
                    OR EXISTS (SELECT 1 FROM [GarantiasCliente] WHERE [Estado] NOT IN ('ACTIVA','VENCIDA','ANULADA','PROCESO'))
                    THROW 51000, N'No se puede revertir Garantías: existen tipos de movimiento o estados incompatibles con el esquema anterior. Se requiere una estrategia de preservación de datos.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasCliente_GarantiasCliente_IdGarantiaClienteAnterior",
                table: "GarantiasCliente");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasCliente_LotesProducto_IdLoteProducto",
                table: "GarantiasCliente");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasCliente_OrdenesServicio_IdOrdenServicioOrigen",
                table: "GarantiasCliente");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioCierre",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_AspNetUsers_IdUsuarioRegistro",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_GarantiasCliente_IdGarantiaCliente",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_LotesProducto_IdLoteProductoReemplazo",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_OrdenesServicio_IdOrdenServicio",
                table: "GarantiasProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_AspNetUsers_IdUsuario",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_FacturaDetalles_IdFacturaDetalle",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_GarantiasProveedor_IdGarantiaProveedor",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_LotesProducto_IdLoteProducto",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_OrdenesServicio_IdOrdenServicio",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesServicio_AspNetUsers_IdUsuarioDecisionCobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesServicio_GarantiasCliente_IdGarantiaCliente",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesServicio_IdGarantiaCliente",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesServicio_IdUsuarioDecisionCobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_Cobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_CostosGarantia",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_Equipo",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_Suspension",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_TipoAtencion",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdFacturaDetalle",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdGarantiaProveedor",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdLoteProducto_CreatedAt_IdMovimientoInventario",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdOperacion_NumeroLinea",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdOrdenServicio",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdUsuario",
                table: "MovimientosInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MovimientoInventario_CostoUnitarioAplicado",
                table: "MovimientosInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MovimientoInventario_Operacion",
                table: "MovimientosInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MovimientoInventario_Tipo",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_LotesProducto_Serial",
                table: "LotesProducto");

            migrationBuilder.DropIndex(
                name: "IX_LotesProducto_SerialFabricante",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_Custodia",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_DisponibilidadIndividualizada",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_Estado",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_GarantiaSinCompra",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_Propiedad",
                table: "LotesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LoteProducto_UnidadIndividualizada",
                table: "LotesProducto");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdGarantiaCliente",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdLoteProductoReemplazo",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdOrdenServicio",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdProveedor_ReferenciaEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdUsuarioCierre",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdUsuarioEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdUsuarioRegistro",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_LoteAbierto",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_Cantidad",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_Costos",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_DestinoFisico",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_Estado",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_LoteReemplazo",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_Origen",
                table: "GarantiasProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaProveedor_TipoResolucion",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasCliente_IdGarantiaClienteAnterior",
                table: "GarantiasCliente");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasCliente_IdLoteProducto",
                table: "GarantiasCliente");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasCliente_IdOrdenServicioOrigen",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_Anterior",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_Estado",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "CoberturaGarantia",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "CostoManoObraInterna",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "CostoServicioExterno",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaDecisionCobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaEntrega",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaFinSuspension",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaInicioSuspension",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "IdGarantiaCliente",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "IdUsuarioDecisionCobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "MotivoDecisionCobertura",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "OtrosCostosGarantia",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "TipoAtencion",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "CostoUnitarioAplicado",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdFacturaDetalle",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdGarantiaProveedor",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdLoteProducto",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdOperacion",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdOrdenServicio",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdUsuario",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "NumeroLinea",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "Custodia",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "EsIndividualizado",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "Propiedad",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "SerialFabricante",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "LotesProducto");

            migrationBuilder.DropColumn(
                name: "Cantidad",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "CostoEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "CostoRetorno",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "DestinoFisico",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaCierre",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaDestinoEfectivo",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaDeteccion",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaRecepcion",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaRegistro",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "FechaUltimaModificacion",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdGarantiaCliente",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdLoteProductoReemplazo",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdOrdenServicio",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdUsuarioCierre",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdUsuarioEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdUsuarioRegistro",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "JustificacionDeteccionRetrospectiva",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "MotivoReclamo",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "Origen",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "ReferenciaDocumentoCompensacion",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "ReferenciaEnvio",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "TipoResolucion",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "ValorRecuperado",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdGarantiaClienteAnterior",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "IdLoteProducto",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "IdOrdenServicioOrigen",
                table: "GarantiasCliente");

            migrationBuilder.DropSequence(
                name: "SerialLoteProducto",
                schema: "dbo");

            migrationBuilder.AlterColumn<int>(
                name: "IdEquipo",
                table: "OrdenesServicio",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Tipo",
                table: "MovimientosInventario",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaFinGarantiaProveedor",
                table: "LotesProducto",
                type: "datetime2",
                nullable: false,
                computedColumnSql: "DATEADD(DAY, [GarantiaProveedorDias], [FechaIngreso])",
                stored: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true,
                oldComputedColumnSql: "CASE WHEN [IdCompraDetalle] IS NOT NULL AND [GarantiaProveedorDias] > 0 THEN DATEADD(DAY, [GarantiaProveedorDias], [FechaIngreso]) END",
                oldStored: false);

            migrationBuilder.AlterColumn<int>(
                name: "IdCompraDetalle",
                table: "LotesProducto",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoInventario_Tipo",
                table: "MovimientosInventario",
                sql: "[Tipo] IN ('COMPRA','VENTA','RESERVA','LIBERACION_RESERVA')");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdLoteProducto",
                table: "GarantiasProveedor",
                column: "IdLoteProducto");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdProveedor",
                table: "GarantiasProveedor",
                column: "IdProveedor");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaProveedor_Estado",
                table: "GarantiasProveedor",
                sql: "[Estado] IN ('ENVIADO','EN_PROCESO','RESUELTO','RECHAZADO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaCliente_Estado",
                table: "GarantiasCliente",
                sql: "[Estado] IN ('ACTIVA','VENCIDA','ANULADA','PROCESO')");
        }
    }
}
