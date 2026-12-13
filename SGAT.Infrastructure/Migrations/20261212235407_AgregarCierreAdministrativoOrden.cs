using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCierreAdministrativoOrden : Migration
    {
        // Comentario que distingue estos cierres de los que hace una persona.
        private const string NotaCierre =
            "Cierre administrativo registrado por la migracion con la fecha de entrega.";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Las órdenes entregadas sin fecha toman la de su último registro ENTREGADO (5).
            migrationBuilder.Sql("""
                UPDATE o
                SET o.FechaEntrega = h.CreatedAt
                FROM dbo.OrdenesServicio o
                CROSS APPLY (
                    SELECT TOP (1) h.CreatedAt
                    FROM dbo.HistorialServicios h
                    WHERE h.IdOrdenServicio = o.IdOrdenServicio AND h.IdEstadoServicio = 5
                    ORDER BY h.IdHistorialServicio DESC
                ) h
                WHERE o.IdEstadoServicio = 5 AND o.FechaEntrega IS NULL;

                IF EXISTS (SELECT 1 FROM dbo.OrdenesServicio WHERE IdEstadoServicio = 5 AND FechaEntrega IS NULL)
                    THROW 51008, 'Hay ordenes entregadas sin fecha ni registro de entrega. Revisalas antes de migrar.', 1;
                """);

            // 2. Columna nueva.
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCierreAdministrativo",
                table: "OrdenesServicio",
                type: "datetime2",
                nullable: true);

            // 3. Cerrar lo ya entregado con su fecha de entrega, dejando la nota en el historial.
            migrationBuilder.Sql(EnLoteAparte($"""
                UPDATE dbo.OrdenesServicio
                SET FechaCierreAdministrativo = FechaEntrega
                WHERE FechaEntrega IS NOT NULL;

                INSERT INTO dbo.HistorialServicios (IdOrdenServicio, IdEstadoServicio, IdUsuario, Comentario, CreatedAt)
                SELECT o.IdOrdenServicio, o.IdEstadoServicio, o.IdUsuarioCrea, '{NotaCierre}', GETDATE()
                FROM dbo.OrdenesServicio o
                WHERE o.FechaEntrega IS NOT NULL AND NOT EXISTS (
                    SELECT 1 FROM dbo.HistorialServicios h
                    WHERE h.IdOrdenServicio = o.IdOrdenServicio AND h.Comentario = '{NotaCierre}');
                """));

            // 4. El índice exige una sola orden sin cierre por equipo. No elegir cuál cerrar.
            migrationBuilder.Sql(EnLoteAparte("""
                IF EXISTS (SELECT 1 FROM dbo.OrdenesServicio
                           WHERE IdEquipo IS NOT NULL AND FechaCierreAdministrativo IS NULL
                           GROUP BY IdEquipo HAVING COUNT(*) > 1)
                    THROW 51009, 'Hay equipos con mas de una orden sin entregar. Revisalos antes de migrar.', 1;
                """));

            // 5. BODEGA es custodia. Solo se corrige el texto original.
            migrationBuilder.Sql("""
                UPDATE dbo.EstadosServicio
                SET Descripcion = N'El equipo está guardado en custodia, pendiente de entrega.'
                WHERE IdEstadoServicio = 7 AND Descripcion = N'La orden está en espera de repuestos.';
                """);

            // 6. Índice y regla. Usan la columna nueva, por eso van en lote aparte.
            migrationBuilder.Sql(EnLoteAparte("""
                CREATE UNIQUE INDEX [UX_OrdenesServicio_EquipoActiva] ON [OrdenesServicio] ([IdEquipo])
                WHERE [IdEquipo] IS NOT NULL AND [FechaCierreAdministrativo] IS NULL;

                ALTER TABLE [OrdenesServicio] ADD CONSTRAINT [CK_OrdenServicio_CierreAdministrativo]
                CHECK ([FechaCierreAdministrativo] IS NULL OR ([FechaEntrega] IS NOT NULL AND [FechaCierreAdministrativo] >= [FechaEntrega]));
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Solo se revierte si Up podría reconstruir cada cierre. Las fechas de entrega
            // recuperadas y las notas del historial se conservan.
            migrationBuilder.Sql(EnLoteAparte("""
                IF EXISTS (SELECT 1 FROM dbo.OrdenesServicio
                           WHERE FechaEntrega IS NOT NULL
                             AND (FechaCierreAdministrativo IS NULL OR FechaCierreAdministrativo <> FechaEntrega))
                    THROW 51012, 'No se puede revertir: se perderia el cierre administrativo de algunas ordenes.', 1;
                """));

            migrationBuilder.DropIndex(
                name: "UX_OrdenesServicio_EquipoActiva",
                table: "OrdenesServicio");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenServicio_CierreAdministrativo",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "FechaCierreAdministrativo",
                table: "OrdenesServicio");
        }

        // SQL Server valida las columnas al compilar el lote. EXEC aplaza esa
        // validación hasta que la columna nueva ya existe.
        private static string EnLoteAparte(string sql) =>
            $"EXEC(N'{sql.Replace("'", "''")}');";
    }
}
