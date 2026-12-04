using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveEstadoServicioToEquipo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesServicio_EstadosServicio_IdEstadoServicio",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesServicio_IdEstadoServicio",
                table: "OrdenesServicio");

            migrationBuilder.AddColumn<int>(
                name: "IdEstadoServicio",
                table: "Equipos",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql("""
                UPDATE e
                SET e.IdEstadoServicio = COALESCE((
                    SELECT TOP (1) o.IdEstadoServicio
                    FROM OrdenesServicio o
                    WHERE o.IdEquipo = e.IdEquipo
                    ORDER BY o.FechaIngreso DESC, o.IdOrdenServicio DESC
                ), 1)
                FROM Equipos e;
                """);

            migrationBuilder.DropColumn(
                name: "EstadoOrden",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "IdEstadoServicio",
                table: "OrdenesServicio");

            migrationBuilder.CreateIndex(
                name: "IX_Equipos_IdEstadoServicio",
                table: "Equipos",
                column: "IdEstadoServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_Equipos_EstadosServicio_IdEstadoServicio",
                table: "Equipos",
                column: "IdEstadoServicio",
                principalTable: "EstadosServicio",
                principalColumn: "IdEstadoServicio");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipos_EstadosServicio_IdEstadoServicio",
                table: "Equipos");

            migrationBuilder.DropIndex(
                name: "IX_Equipos_IdEstadoServicio",
                table: "Equipos");

            migrationBuilder.DropColumn(
                name: "IdEstadoServicio",
                table: "Equipos");

            migrationBuilder.AddColumn<int>(
                name: "IdEstadoServicio",
                table: "OrdenesServicio",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "EstadoOrden",
                table: "OrdenesServicio",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesServicio_IdEstadoServicio",
                table: "OrdenesServicio",
                column: "IdEstadoServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesServicio_EstadosServicio_IdEstadoServicio",
                table: "OrdenesServicio",
                column: "IdEstadoServicio",
                principalTable: "EstadosServicio",
                principalColumn: "IdEstadoServicio");
        }
    }
}
