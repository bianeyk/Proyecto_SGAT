using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTarifaImpuestoFacturaDetalle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TarifaImpuesto",
                table: "FacturaDetalles",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 19m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TarifaImpuesto",
                table: "FacturaDetalles");
        }
    }
}
