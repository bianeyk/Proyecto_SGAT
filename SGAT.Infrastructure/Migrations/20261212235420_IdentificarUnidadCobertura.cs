using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IdentificarUnidadCobertura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // No elegir cuál cobertura conservar si una unidad tiene dos.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.GarantiasCliente
                           WHERE IdLoteProducto IS NOT NULL AND IdGarantiaClienteAnterior IS NULL
                           GROUP BY IdFacturaDetalle, IdLoteProducto HAVING COUNT(*) > 1)
                    THROW 51010, 'Hay unidades con mas de una cobertura. Revisalas antes de migrar.', 1;
                """);

            migrationBuilder.AddColumn<int>(
                name: "NumeroUnidad",
                table: "GarantiasCliente",
                type: "int",
                nullable: true);

            // Los índices y la regla usan la columna nueva: EXEC aplaza su validación hasta que exista.
            migrationBuilder.Sql("""
                EXEC(N'CREATE UNIQUE INDEX [UX_GarantiasCliente_UnidadLote]
                ON [GarantiasCliente] ([IdFacturaDetalle], [IdLoteProducto])
                WHERE [IdLoteProducto] IS NOT NULL AND [NumeroUnidad] IS NULL AND [IdGarantiaClienteAnterior] IS NULL;

                CREATE UNIQUE INDEX [UX_GarantiasCliente_UnidadNumero]
                ON [GarantiasCliente] ([IdFacturaDetalle], [NumeroUnidad])
                WHERE [NumeroUnidad] IS NOT NULL AND [IdGarantiaClienteAnterior] IS NULL;

                ALTER TABLE [GarantiasCliente] ADD CONSTRAINT [CK_GarantiaCliente_NumeroUnidad] CHECK ([NumeroUnidad] > 0);');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.GarantiasCliente WHERE NumeroUnidad IS NOT NULL)
                    THROW 51013, 'No se puede revertir: se perderia el numero de unidad de algunas coberturas.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_UnidadLote",
                table: "GarantiasCliente");

            migrationBuilder.DropIndex(
                name: "UX_GarantiasCliente_UnidadNumero",
                table: "GarantiasCliente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GarantiaCliente_NumeroUnidad",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "NumeroUnidad",
                table: "GarantiasCliente");
        }
    }
}
