using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PermitirSolicitudSinGarantia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_CoberturaAbierta",
                table: "SolicitudesGarantia");

            migrationBuilder.AlterColumn<int>(
                name: "IdGarantiaCliente",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "IdFacturaDetalle",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: true);

            // Las solicitudes que ya existen toman la línea de factura de su garantía.
            migrationBuilder.Sql("""
                EXEC(N'UPDATE s SET IdFacturaDetalle = g.IdFacturaDetalle
                FROM SolicitudesGarantia s JOIN GarantiasCliente g ON g.IdGarantiaCliente = s.IdGarantiaCliente');
                """);

            migrationBuilder.AlterColumn<int>(
                name: "IdFacturaDetalle",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdFacturaDetalle",
                table: "SolicitudesGarantia",
                column: "IdFacturaDetalle");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_CoberturaAbierta",
                table: "SolicitudesGarantia",
                column: "IdGarantiaCliente",
                unique: true,
                filter: "[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia",
                column: "IdFacturaDetalle",
                unique: true,
                filter: "[Estado] <> 'CERRADA' AND [IdGarantiaCliente] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SolicitudGarantia_AprobadaConGarantia",
                table: "SolicitudesGarantia",
                sql: "[Decision] <> 'APROBADA' OR [IdGarantiaCliente] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_SolicitudesGarantia_FacturaDetalles_IdFacturaDetalle",
                table: "SolicitudesGarantia",
                column: "IdFacturaDetalle",
                principalTable: "FacturaDetalles",
                principalColumn: "IdFacturaDetalle");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // El modelo anterior no puede guardarlas: se detiene en vez de perderlas.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM SolicitudesGarantia WHERE IdGarantiaCliente IS NULL)
                    THROW 51007, N'Hay solicitudes sin garantía registrada. No se puede revertir sin perderlas.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesGarantia_FacturaDetalles_IdFacturaDetalle",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudesGarantia_IdFacturaDetalle",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_CoberturaAbierta",
                table: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "UX_SolicitudesGarantia_LineaSinGarantia",
                table: "SolicitudesGarantia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SolicitudGarantia_AprobadaConGarantia",
                table: "SolicitudesGarantia");

            migrationBuilder.DropColumn(
                name: "IdFacturaDetalle",
                table: "SolicitudesGarantia");

            migrationBuilder.AlterColumn<int>(
                name: "IdGarantiaCliente",
                table: "SolicitudesGarantia",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_CoberturaAbierta",
                table: "SolicitudesGarantia",
                column: "IdGarantiaCliente",
                unique: true,
                filter: "[Estado] <> 'CERRADA'");
        }
    }
}
