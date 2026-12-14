using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CrearSolicitudesGarantia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las atenciones de garantía abiertas se guardan como órdenes: revisarlas antes de migrar.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.OrdenesServicio
                           WHERE IdGarantiaCliente IS NOT NULL AND FechaEntrega IS NULL AND IdEstadoServicio <> 5)
                    THROW 51007, 'Hay atenciones de garantia sin entregar. Terminalas o revisalas antes de migrar.', 1;
                """);

            migrationBuilder.AddColumn<int>(
                name: "IdSolicitudGarantia",
                table: "GarantiasProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdSolicitudOrigen",
                table: "GarantiasCliente",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SolicitudesGarantia",
                columns: table => new
                {
                    IdSolicitudGarantia = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    IdGarantiaCliente = table.Column<int>(type: "int", nullable: false),
                    IdEquipo = table.Column<int>(type: "int", nullable: true),
                    IdOrdenServicio = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    FallaReportada = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EstadoFisico = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Accesorios = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdUsuarioRecibe = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FechaRecepcion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdTecnico = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaAsignacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Causa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Hallazgos = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Recomendacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IdUsuarioDiagnostico = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaDiagnostico = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Decision = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MotivoDecision = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IdUsuarioDecision = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaDecision = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaInicioSuspension = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaFinSuspension = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CostoManoObraInterna = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CostoServicioExterno = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OtrosCostos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    FechaEntrega = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCierre = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesGarantia", x => x.IdSolicitudGarantia);
                    table.CheckConstraint("CK_SolicitudGarantia_Cierre", "[Estado] <> 'CERRADA' OR ([Decision] <> 'PENDIENTE' AND [FechaEntrega] IS NOT NULL AND [FechaCierre] IS NOT NULL)");
                    table.CheckConstraint("CK_SolicitudGarantia_Costos", "[CostoManoObraInterna] >= 0 AND [CostoServicioExterno] >= 0 AND [OtrosCostos] >= 0");
                    table.CheckConstraint("CK_SolicitudGarantia_DatosDecision", "[Decision] = 'PENDIENTE' OR ([MotivoDecision] IS NOT NULL AND [IdUsuarioDecision] IS NOT NULL AND [FechaDecision] IS NOT NULL)");
                    table.CheckConstraint("CK_SolicitudGarantia_Decision", "[Decision] IN ('PENDIENTE','APROBADA','RECHAZADA')");
                    table.CheckConstraint("CK_SolicitudGarantia_Estado", "[Estado] IN ('RECIBIDA','EN_EVALUACION','EN_GESTION','LISTA_ENTREGA','CERRADA')");
                    table.CheckConstraint("CK_SolicitudGarantia_Suspension", "[FechaFinSuspension] IS NULL OR ([FechaInicioSuspension] IS NOT NULL AND [FechaFinSuspension] >= [FechaInicioSuspension])");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_AspNetUsers_IdTecnico",
                        column: x => x.IdTecnico,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_AspNetUsers_IdUsuarioDecision",
                        column: x => x.IdUsuarioDecision,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_AspNetUsers_IdUsuarioDiagnostico",
                        column: x => x.IdUsuarioDiagnostico,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_AspNetUsers_IdUsuarioRecibe",
                        column: x => x.IdUsuarioRecibe,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_Equipos_IdEquipo",
                        column: x => x.IdEquipo,
                        principalTable: "Equipos",
                        principalColumn: "IdEquipo");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_GarantiasCliente_IdGarantiaCliente",
                        column: x => x.IdGarantiaCliente,
                        principalTable: "GarantiasCliente",
                        principalColumn: "IdGarantiaCliente");
                    table.ForeignKey(
                        name: "FK_SolicitudesGarantia_OrdenesServicio_IdOrdenServicio",
                        column: x => x.IdOrdenServicio,
                        principalTable: "OrdenesServicio",
                        principalColumn: "IdOrdenServicio");
                });

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasProveedor_IdSolicitudGarantia",
                table: "GarantiasProveedor",
                column: "IdSolicitudGarantia");

            migrationBuilder.CreateIndex(
                name: "IX_GarantiasCliente_IdSolicitudOrigen",
                table: "GarantiasCliente",
                column: "IdSolicitudOrigen");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_Codigo",
                table: "SolicitudesGarantia",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdEquipo",
                table: "SolicitudesGarantia",
                column: "IdEquipo");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdGarantiaCliente",
                table: "SolicitudesGarantia",
                column: "IdGarantiaCliente");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdOrdenServicio",
                table: "SolicitudesGarantia",
                column: "IdOrdenServicio",
                unique: true,
                filter: "[IdOrdenServicio] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdTecnico_Estado",
                table: "SolicitudesGarantia",
                columns: new[] { "IdTecnico", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdUsuarioDecision",
                table: "SolicitudesGarantia",
                column: "IdUsuarioDecision");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdUsuarioDiagnostico",
                table: "SolicitudesGarantia",
                column: "IdUsuarioDiagnostico");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesGarantia_IdUsuarioRecibe",
                table: "SolicitudesGarantia",
                column: "IdUsuarioRecibe");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudesGarantia_CoberturaAbierta",
                table: "SolicitudesGarantia",
                column: "IdGarantiaCliente",
                unique: true,
                filter: "[Estado] <> 'CERRADA'");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasCliente_SolicitudesGarantia_IdSolicitudOrigen",
                table: "GarantiasCliente",
                column: "IdSolicitudOrigen",
                principalTable: "SolicitudesGarantia",
                principalColumn: "IdSolicitudGarantia");

            migrationBuilder.AddForeignKey(
                name: "FK_GarantiasProveedor_SolicitudesGarantia_IdSolicitudGarantia",
                table: "GarantiasProveedor",
                column: "IdSolicitudGarantia",
                principalTable: "SolicitudesGarantia",
                principalColumn: "IdSolicitudGarantia");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.SolicitudesGarantia)
                    THROW 51011, 'No se puede revertir: se perderian las reclamaciones guardadas.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasCliente_SolicitudesGarantia_IdSolicitudOrigen",
                table: "GarantiasCliente");

            migrationBuilder.DropForeignKey(
                name: "FK_GarantiasProveedor_SolicitudesGarantia_IdSolicitudGarantia",
                table: "GarantiasProveedor");

            migrationBuilder.DropTable(
                name: "SolicitudesGarantia");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasProveedor_IdSolicitudGarantia",
                table: "GarantiasProveedor");

            migrationBuilder.DropIndex(
                name: "IX_GarantiasCliente_IdSolicitudOrigen",
                table: "GarantiasCliente");

            migrationBuilder.DropColumn(
                name: "IdSolicitudGarantia",
                table: "GarantiasProveedor");

            migrationBuilder.DropColumn(
                name: "IdSolicitudOrigen",
                table: "GarantiasCliente");
        }
    }
}
