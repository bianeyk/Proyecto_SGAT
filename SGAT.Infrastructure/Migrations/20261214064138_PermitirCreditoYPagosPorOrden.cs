using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PermitirCreditoYPagosPorOrden : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PagoCartera_MetodoPago",
                table: "PagosCartera");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Factura_MetodoPago",
                table: "Facturas");

            migrationBuilder.AlterColumn<int>(
                name: "IdFactura",
                table: "PagosCartera",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "IdUsuario",
                table: "PagosCartera",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAutorizacionCredito",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVencimientoCredito",
                table: "OrdenesServicio",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdUsuarioAutorizaCredito",
                table: "OrdenesServicio",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObservacionesCredito",
                table: "OrdenesServicio",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorCredito",
                table: "OrdenesServicio",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosCartera_IdUsuario",
                table: "PagosCartera",
                column: "IdUsuario");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PagoCartera_MetodoPago",
                table: "PagosCartera",
                sql: "[MetodoPago] IN ('EFECTIVO','TRANSFERENCIA','TARJETA_DEBITO','TARJETA_CREDITO','OTRO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PagoCartera_Origen",
                table: "PagosCartera",
                sql: "[IdFactura] IS NOT NULL OR ([IdOrdenServicio] IS NOT NULL AND [IdUsuario] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesServicio_IdUsuarioAutorizaCredito",
                table: "OrdenesServicio",
                column: "IdUsuarioAutorizaCredito");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicio_Credito",
                table: "OrdenesServicio",
                sql: "([ValorCredito] IS NULL AND [FechaVencimientoCredito] IS NULL AND [FechaAutorizacionCredito] IS NULL AND [IdUsuarioAutorizaCredito] IS NULL AND [ObservacionesCredito] IS NULL) OR ([ValorCredito] > 0 AND [ValorCredito] IS NOT NULL AND [FechaVencimientoCredito] IS NOT NULL AND [FechaAutorizacionCredito] IS NOT NULL AND [IdUsuarioAutorizaCredito] IS NOT NULL AND [FechaVencimientoCredito] >= CONVERT(date, [FechaAutorizacionCredito]))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Factura_MetodoPago",
                table: "Facturas",
                sql: "[MetodoPago] IN ('EFECTIVO','TRANSFERENCIA','TARJETA','TARJETA_DEBITO','TARJETA_CREDITO','OTRO')");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesServicio_AspNetUsers_IdUsuarioAutorizaCredito",
                table: "OrdenesServicio",
                column: "IdUsuarioAutorizaCredito",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PagosCartera_AspNetUsers_IdUsuario",
                table: "PagosCartera",
                column: "IdUsuario",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // El modelo anterior no guarda créditos ni pagos sin factura: se detiene en vez de perder dinero registrado.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM PagosCartera WHERE IdFactura IS NULL OR MetodoPago IN ('TARJETA_DEBITO','TARJETA_CREDITO'))
                    OR EXISTS (SELECT 1 FROM OrdenesServicio WHERE ValorCredito IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM Facturas WHERE MetodoPago IN ('TARJETA_DEBITO','TARJETA_CREDITO'))
                    THROW 51015, N'Hay créditos, pagos de órdenes o pagos con tarjeta. No se puede revertir sin perderlos.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesServicio_AspNetUsers_IdUsuarioAutorizaCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropForeignKey(
                name: "FK_PagosCartera_AspNetUsers_IdUsuario",
                table: "PagosCartera");

            migrationBuilder.DropIndex(
                name: "IX_PagosCartera_IdUsuario",
                table: "PagosCartera");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PagoCartera_MetodoPago",
                table: "PagosCartera");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PagoCartera_Origen",
                table: "PagosCartera");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesServicio_IdUsuarioAutorizaCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_Credito",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Factura_MetodoPago",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "IdUsuario",
                table: "PagosCartera");

            migrationBuilder.DropColumn(
                name: "FechaAutorizacionCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaVencimientoCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "IdUsuarioAutorizaCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "ObservacionesCredito",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "ValorCredito",
                table: "OrdenesServicio");

            migrationBuilder.AlterColumn<int>(
                name: "IdFactura",
                table: "PagosCartera",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PagoCartera_MetodoPago",
                table: "PagosCartera",
                sql: "[MetodoPago] IN ('EFECTIVO','TRANSFERENCIA','OTRO')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Factura_MetodoPago",
                table: "Facturas",
                sql: "[MetodoPago] IN ('EFECTIVO','TRANSFERENCIA','TARJETA','OTRO')");
        }
    }
}
