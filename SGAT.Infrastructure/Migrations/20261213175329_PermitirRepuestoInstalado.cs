using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PermitirRepuestoInstalado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_Estado",
                table: "OrdenServicioDetalleProductos");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_Estado",
                table: "OrdenServicioDetalleProductos",
                sql: "[Estado] IN ('RESERVADO','ENTREGADO','CANCELADO','DEVUELTO','INSTALADO')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_Estado",
                table: "OrdenServicioDetalleProductos");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenServicioDetalleProducto_Estado",
                table: "OrdenServicioDetalleProductos",
                sql: "[Estado] IN ('RESERVADO','ENTREGADO','CANCELADO','DEVUELTO')");
        }
    }
}
