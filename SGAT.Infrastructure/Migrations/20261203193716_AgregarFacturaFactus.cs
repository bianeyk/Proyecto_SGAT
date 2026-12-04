using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGAT.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFacturaFactus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FacturasFactus",
                columns: table => new
                {
                    CodigoReferencia = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Cliente_CodigoTipoDocumento = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Cliente_Identificacion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Cliente_CodigoOrganizacionLegal = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturasFactus", x => x.CodigoReferencia);
                });

            migrationBuilder.CreateTable(
                name: "FacturasFactusItems",
                columns: table => new
                {
                    FacturaFactusCodigoReferencia = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoReferencia = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CodigoUnidadMedida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CodigoEstandar = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturasFactusItems", x => new { x.FacturaFactusCodigoReferencia, x.Id });
                    table.ForeignKey(
                        name: "FK_FacturasFactusItems_FacturasFactus_FacturaFactusCodigoReferencia",
                        column: x => x.FacturaFactusCodigoReferencia,
                        principalTable: "FacturasFactus",
                        principalColumn: "CodigoReferencia",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FacturasFactusPagos",
                columns: table => new
                {
                    FacturaFactusCodigoReferencia = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormaPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CodigoMetodoPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturasFactusPagos", x => new { x.FacturaFactusCodigoReferencia, x.Id });
                    table.ForeignKey(
                        name: "FK_FacturasFactusPagos_FacturasFactus_FacturaFactusCodigoReferencia",
                        column: x => x.FacturaFactusCodigoReferencia,
                        principalTable: "FacturasFactus",
                        principalColumn: "CodigoReferencia",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FacturasFactusItemsImpuestos",
                columns: table => new
                {
                    ItemFacturaFactusFacturaFactusCodigoReferencia = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ItemFacturaFactusId = table.Column<int>(type: "int", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tarifa = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturasFactusItemsImpuestos", x => new { x.ItemFacturaFactusFacturaFactusCodigoReferencia, x.ItemFacturaFactusId, x.Id });
                    table.ForeignKey(
                        name: "FK_FacturasFactusItemsImpuestos_FacturasFactusItems_ItemFacturaFactusFacturaFactusCodigoReferencia_ItemFacturaFactusId",
                        columns: x => new { x.ItemFacturaFactusFacturaFactusCodigoReferencia, x.ItemFacturaFactusId },
                        principalTable: "FacturasFactusItems",
                        principalColumns: new[] { "FacturaFactusCodigoReferencia", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FacturasFactusItemsImpuestos");

            migrationBuilder.DropTable(
                name: "FacturasFactusPagos");

            migrationBuilder.DropTable(
                name: "FacturasFactusItems");

            migrationBuilder.DropTable(
                name: "FacturasFactus");
        }
    }
}
