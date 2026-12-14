using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAvanceTecnicoHistorial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EstadoOrden",
                table: "HistorialServicios",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.HistorialServicios WHERE EstadoOrden IS NOT NULL)
                    THROW 51014, 'No se puede revertir: se perderia el avance tecnico del historial.', 1;
                """);

            migrationBuilder.DropColumn(
                name: "EstadoOrden",
                table: "HistorialServicios");
        }
    }
}
