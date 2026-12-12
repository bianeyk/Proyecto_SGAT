using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestaurarEstadoServicioOrdenExperimental : Migration
    {
        // Estado que le corresponde a cada orden. Up lo guarda y Down lo usa para
        // comprobar que no se pierde nada al quitar la columna.
        // - Garantía o sin equipo: su último historial; sin historial, RECIBIDO (1).
        // - Normal y la más reciente de su equipo: el estado del equipo.
        // - Normal anterior: su último historial; sin historial queda en NULL.
        private const string EstadoPorOrden = """
            WITH Ordenes AS (
                SELECT o.IdOrdenServicio,
                       e.IdEstadoServicio AS EstadoEquipo,
                       CASE WHEN o.IdGarantiaCliente IS NOT NULL OR o.IdEquipo IS NULL
                            THEN 1 ELSE 0 END AS UsaEstadoPropio,
                       ROW_NUMBER() OVER (PARTITION BY o.IdEquipo
                            ORDER BY o.FechaIngreso DESC, o.IdOrdenServicio DESC) AS Posicion,
                       (SELECT TOP (1) h.IdEstadoServicio
                        FROM dbo.HistorialServicios h
                        WHERE h.IdOrdenServicio = o.IdOrdenServicio
                        ORDER BY h.IdHistorialServicio DESC) AS UltimoHistorial
                FROM dbo.OrdenesServicio o
                LEFT JOIN dbo.Equipos e ON e.IdEquipo = o.IdEquipo
            ), Calculado AS (
                SELECT IdOrdenServicio,
                       CASE WHEN UsaEstadoPropio = 1 THEN COALESCE(UltimoHistorial, 1)
                            WHEN Posicion = 1 THEN EstadoEquipo
                            ELSE UltimoHistorial END AS Estado
                FROM Ordenes
            )

            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Detenerse si la base ya tiene la columna por otro camino.
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.OrdenesServicio', N'IdEstadoServicio') IS NOT NULL
                    THROW 51003, 'La columna IdEstadoServicio ya existe.', 1;
                """);

            // 2. Agregar la columna vacía para poder llenarla.
            migrationBuilder.AddColumn<int>(
                name: "IdEstadoServicio",
                table: "OrdenesServicio",
                type: "int",
                nullable: true);

            // 3. Dar a cada orden su propio estado.
            migrationBuilder.Sql(EnLoteAparte(EstadoPorOrden + """
                UPDATE o
                SET o.IdEstadoServicio = c.Estado
                FROM dbo.OrdenesServicio o
                INNER JOIN Calculado c ON c.IdOrdenServicio = o.IdOrdenServicio;
                """));

            // 4. No inventar un estado: si falta alguno, se revierte todo.
            migrationBuilder.Sql(EnLoteAparte("""
                DECLARE @faltantes int = (
                    SELECT COUNT(*) FROM dbo.OrdenesServicio WHERE IdEstadoServicio IS NULL);
                IF @faltantes > 0
                BEGIN
                    DECLARE @mensaje nvarchar(200) = CONCAT(
                        N'Hay ', @faltantes, N' ordenes sin historial para determinar su estado. Revisalas antes de migrar.');
                    THROW 51006, @mensaje, 1;
                END;
                """));

            // 5. EstadoOrden se creó en 0: tomar el último estado técnico del historial.
            migrationBuilder.Sql(EnLoteAparte("""
                UPDATE o
                SET o.EstadoOrden = CASE t.IdEstadoServicio
                    WHEN 2 THEN 1   -- DIAGNOSTICO: EnDiagnostico
                    WHEN 7 THEN 2   -- BODEGA: EsperandoRepuestos
                    WHEN 3 THEN 3   -- EN_REPARACION: EnReparacion
                    WHEN 4 THEN 4   -- LISTO: Finalizado
                    ELSE 0 END      -- RECIBIDO: PendienteRevision
                FROM dbo.OrdenesServicio o
                CROSS APPLY (
                    SELECT TOP (1) h.IdEstadoServicio
                    FROM dbo.HistorialServicios h
                    WHERE h.IdOrdenServicio = o.IdOrdenServicio
                      AND h.IdEstadoServicio IN (1, 2, 3, 4, 7)
                    ORDER BY h.IdHistorialServicio DESC
                ) t
                WHERE o.EstadoOrden = 0;
                """));

            // 6. Ya con datos, dejarla obligatoria, con índice y clave foránea.
            migrationBuilder.AlterColumn<int>(
                name: "IdEstadoServicio",
                table: "OrdenesServicio",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesServicio_IdEstadoServicio",
                table: "OrdenesServicio",
                column: "IdEstadoServicio");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesServicio_EstadosServicio_IdEstadoServicio",
                table: "OrdenesServicio",
                column: "IdEstadoServicio",
                principalTable: "EstadosServicio",
                principalColumn: "IdEstadoServicio",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Solo se puede revertir si Up podría reconstruir cada estado.
            migrationBuilder.Sql(EnLoteAparte(EstadoPorOrden + """
                SELECT o.IdOrdenServicio
                INTO #OrdenesSinRespaldo
                FROM dbo.OrdenesServicio o
                INNER JOIN Calculado c ON c.IdOrdenServicio = o.IdOrdenServicio
                WHERE c.Estado IS NULL OR c.Estado <> o.IdEstadoServicio;

                IF EXISTS (SELECT 1 FROM #OrdenesSinRespaldo)
                    THROW 51005, 'No se puede revertir: hay ordenes cuyo estado se perderia.', 1;
                """));

            // 2. Quitar clave foránea, índice y columna.
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesServicio_EstadosServicio_IdEstadoServicio",
                table: "OrdenesServicio");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesServicio_IdEstadoServicio",
                table: "OrdenesServicio");

            migrationBuilder.DropColumn(
                name: "IdEstadoServicio",
                table: "OrdenesServicio");
        }

        // SQL Server valida las columnas al compilar el lote. EXEC aplaza esa
        // validación hasta que la columna nueva ya existe.
        private static string EnLoteAparte(string sql) =>
            $"EXEC(N'{sql.Replace("'", "''")}');";
    }
}
