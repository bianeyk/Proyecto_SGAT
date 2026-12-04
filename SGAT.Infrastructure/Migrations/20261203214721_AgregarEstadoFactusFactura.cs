using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEstadoFactusFactura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CufeFactus",
                table: "Facturas",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoFacturaFactus",
                table: "Facturas",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FacturaElectronicaSolicitada",
                table: "Facturas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NumeroFacturaFactus",
                table: "Facturas",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaFactus",
                table: "Facturas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RespuestaFactus",
                table: "Facturas",
                type: "varchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SolicitudFactusJson",
                table: "Facturas",
                type: "varchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_ReferenciaFactus",
                table: "Facturas",
                column: "ReferenciaFactus",
                unique: true,
                filter: "[ReferenciaFactus] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Facturas_ReferenciaFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "CufeFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "EstadoFacturaFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "FacturaElectronicaSolicitada",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "NumeroFacturaFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "ReferenciaFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "RespuestaFactus",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "SolicitudFactusJson",
                table: "Facturas");
        }
    }
}
