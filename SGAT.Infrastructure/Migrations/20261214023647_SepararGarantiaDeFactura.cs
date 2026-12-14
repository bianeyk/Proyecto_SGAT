using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SepararGarantiaDeFactura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_UnidadLote",
                table: "GarantiasCliente");

            migrationBuilder.AlterColumn<int>(
                name: "IdFacturaDetalle",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "IdCliente",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdOrdenServicioOrigen",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaSoporte",
                table: "SolicitudesGarantia",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoSoporte",
                table: "SolicitudesGarantia",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GarantiaDias",
                table: "Servicios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GarantiaDias",
                table: "Productos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GarantiaDias",
                table: "OrdenServicioDetalleProductos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GarantiaDias",
                table: "OrdenesServicio",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "IdFacturaDetalle",
                table: "GarantiasCliente",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Condicion",
                table: "GarantiasCliente",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVencimiento",
                table: "Facturas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GarantiaDias",
                table: "FacturaDetalles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdCliente",
                table: "SolicitudesGarantia",
                column: "IdCliente");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdOrdenServicioOrigen",
                table: "SolicitudesGarantia",
                column: "IdOrdenServicioOrigen");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia",
                column: "IdFacturaDetalle",
                unique: true,
                filter: "[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL AND [IdFacturaDetalle] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_OrdenSinGarantia",
                table: "SolicitudesGarantia",
                column: "IdOrdenServicioOrigen",
                unique: true,
                filter: "[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL AND [IdOrdenServicioOrigen] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SolicitudGarantia_Origen",
                table: "SolicitudesGarantia",
                sql: "[IdGarantiaCliente] IS NOT NULL OR [IdFacturaDetalle] IS NOT NULL OR [IdOrdenServicioOrigen] IS NOT NULL OR ([IdCliente] IS NOT NULL AND [TipoSoporte] IS NOT NULL AND [ReferenciaSoporte] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SolicitudGarantia_TipoSoporte",
                table: "SolicitudesGarantia",
                sql: "[TipoSoporte] IN ('FACTURA','COMPROBANTE_PAGO','ACTA_ENTREGA','CONTRATO','OTRO_DOCUMENTO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Servicio_GarantiaDias",
                table: "Servicios",
                sql: "[GarantiaDias] BETWEEN 1 AND 3650");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_GarantiaDias",
                table: "Productos",
                sql: "[GarantiaDias] BETWEEN 1 AND 3650");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_GarantiaDias",
                table: "OrdenServicioDetalleProductos",
                sql: "[GarantiaDias] BETWEEN 1 AND 3650");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_GarantiaDias",
                table: "OrdenesServicio",
                sql: "[GarantiaDias] BETWEEN 1 AND 3650");

            migrationBuilder.CreateIndex(
                name: "UX_GarantiasCliente_ServicioOrden",
                table: "GarantiasCliente",
                column: "IdOrdenServicioOrigen",
                unique: true,
                filter: "[IdOrdenServicioOrigen] IS NOT NULL AND [IdLoteProducto] IS NULL AND [NumeroUnidad] IS NULL AND [IdGarantiaClienteAnterior] IS NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "UX_GarantiasCliente_UnidadLote",
                table: "GarantiasCliente",
                columns: new[] { "IdFacturaDetalle", "IdLoteProducto" },
                unique: true,
                filter: "[IdFacturaDetalle] IS NOT NULL AND [IdLoteProducto] IS NOT NULL AND [NumeroUnidad] IS NULL AND [IdGarantiaClienteAnterior] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_GarantiasCliente_UnidadOrden",
                table: "GarantiasCliente",
                columns: new[] { "IdOrdenServicioOrigen", "IdLoteProducto" },
                unique: true,
                filter: "[IdOrdenServicioOrigen] IS NOT NULL AND [IdLoteProducto] IS NOT NULL AND [IdGarantiaClienteAnterior] IS NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaCliente_Condicion",
                table: "GarantiasCliente",
                sql: "[Condicion] IN ('NUEVO','USADO','REMANUFACTURADO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GarantiaCliente_Origen",
                table: "GarantiasCliente",
                sql: "[IdFacturaDetalle] IS NOT NULL OR [IdOrdenServicioOrigen] IS NOT NULL OR [IdSolicitudOrigen] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Factura_FechaVencimiento",
                table: "Facturas",
                sql: "[FechaVencimiento] >= CONVERT(date, [FechaFactura])");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FacturaDetalle_GarantiaDias",
                table: "FacturaDetalles",
                sql: "[GarantiaDias] BETWEEN 1 AND 3650");

            migrationBuilder.AddForeignKey(
                name: "FK_SolicitudesGarantia_Clientes_IdCliente",
                table: "SolicitudesGarantia",
                column: "IdCliente",
                principalTable: "Clientes",
                principalColumn: "IdCliente");

            migrationBuilder.AddForeignKey(
                name: "FK_SolicitudesGarantia_OrdenesServicio_IdOrdenServicioOrigen",
                table: "SolicitudesGarantia",
                column: "IdOrdenServicioOrigen",
                principalTable: "OrdenesServicio",
                principalColumn: "IdOrdenServicio");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // El modelo anterior exige la factura: se detiene en vez de perder garantías o reclamaciones.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM SolicitudesGarantia WHERE IdFacturaDetalle IS NULL)
                    OR EXISTS (SELECT 1 FROM GarantiasCliente WHERE IdFacturaDetalle IS NULL)
                    THROW 51008, N'Hay garantías o solicitudes sin factura. No se puede revertir sin perderlas.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesGarantia_Clientes_IdCliente",
                table: "SolicitudesGarantia");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesGarantia_OrdenesServicio_IdOrdenServicioOrigen",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudesGarantia_IdCliente",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudesGarantia_IdOrdenServicioOrigen",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_OrdenSinGarantia",
                table: "SolicitudesGarantia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SolicitudGarantia_Origen",
                table: "SolicitudesGarantia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SolicitudGarantia_TipoSoporte",
                table: "SolicitudesGarantia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Servicio_GarantiaDias",
                table: "Servicios");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_GarantiaDias",
                table: "Productos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_GarantiaDias",
                table: "OrdenServicioDetalleProductos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_GarantiaDias",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_ServicioOrden",
                table: "GarantiasCliente");

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_UnidadLote",
                table: "GarantiasCliente");

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_UnidadOrden",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_Condicion",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_Origen",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Factura_FechaVencimiento",
                table: "Facturas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FacturaDetalle_GarantiaDias",
                table: "FacturaDetalles");

            migrationBuilder.DropColumn(
                name: "IdCliente",
                table: "SolicitudesGarantia");

            migrationBuilder.DropColumn(
                name: "IdOrdenServicioOrigen",
                table: "SolicitudesGarantia");

            migrationBuilder.DropColumn(
                name: "ReferenciaSoporte",
                table: "SolicitudesGarantia");

            migrationBuilder.DropColumn(
                name: "TipoSoporte",
                table: "SolicitudesGarantia");

            migrationBuilder.DropColumn(
                name: "GarantiaDias",
                table: "Servicios");

            migrationBuilder.DropColumn(
                name: "GarantiaDias",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "GarantiaDias",
                table: "OrdenServicioDetalleProductos");

            migrationBuilder.DropColumn(
                name: "GarantiaDias",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "Condicion",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "FechaVencimiento",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "GarantiaDias",
                table: "FacturaDetalles");

            migrationBuilder.AlterColumn<int>(
                name: "IdFacturaDetalle",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "IdFacturaDetalle",
                table: "GarantiasCliente",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia",
                column: "IdFacturaDetalle",
                unique: true,
                filter: "[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_GarantiasCliente_UnidadLote",
                table: "GarantiasCliente",
                columns: new[] { "IdFacturaDetalle", "IdLoteProducto" },
                unique: true,
                filter: "[IdLoteProducto] IS NOT NULL AND [NumeroUnidad] IS NULL AND [IdGarantiaClienteAnterior] IS NULL");
        }
    }
}
