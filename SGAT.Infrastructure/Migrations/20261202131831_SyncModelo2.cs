using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelo2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Telefono",
                table: "Proveedores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_Nombre",
                table: "Proveedores",
                column: "Nombre");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Proveedor_Nit_NoVacio",
                table: "Proveedores",
                sql: "LEN(LTRIM(RTRIM([Nit]))) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Proveedor_Nombre_NoVacio",
                table: "Proveedores",
                sql: "LEN(LTRIM(RTRIM([Nombre]))) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Proveedor_Telefono_NoVacio",
                table: "Proveedores",
                sql: "LEN(LTRIM(RTRIM([Telefono]))) > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proveedores_Nombre",
                table: "Proveedores");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Proveedor_Nit_NoVacio",
                table: "Proveedores");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Proveedor_Nombre_NoVacio",
                table: "Proveedores");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Proveedor_Telefono_NoVacio",
                table: "Proveedores");

            migrationBuilder.AlterColumn<string>(
                name: "Telefono",
                table: "Proveedores",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }
    }
}
