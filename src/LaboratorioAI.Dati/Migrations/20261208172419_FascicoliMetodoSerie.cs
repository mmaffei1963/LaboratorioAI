using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class FascicoliMetodoSerie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ImpostazioniFascicoloMetodo",
                schema: "qualita",
                columns: table => new
                {
                    IdImpostazioneFascicoloMetodo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChiaveMetodo = table.Column<string>(type: "nvarchar(850)", maxLength: 850, nullable: false),
                    Scelto = table.Column<bool>(type: "bit", nullable: false),
                    PtAnni = table.Column<int>(type: "int", nullable: true),
                    PtDal = table.Column<DateTime>(type: "date", nullable: true),
                    PtAl = table.Column<DateTime>(type: "date", nullable: true),
                    DoppiAnni = table.Column<int>(type: "int", nullable: true),
                    DoppiDal = table.Column<DateTime>(type: "date", nullable: true),
                    DoppiAl = table.Column<DateTime>(type: "date", nullable: true),
                    DiluizioniAnni = table.Column<int>(type: "int", nullable: true),
                    DiluizioniDal = table.Column<DateTime>(type: "date", nullable: true),
                    DiluizioniAl = table.Column<DateTime>(type: "date", nullable: true),
                    DataModificaUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificatoDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImpostazioniFascicoloMetodo", x => x.IdImpostazioneFascicoloMetodo);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImpostazioniFascicoloMetodo_ChiaveMetodo",
                schema: "qualita",
                table: "ImpostazioniFascicoloMetodo",
                column: "ChiaveMetodo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImpostazioniFascicoloMetodo",
                schema: "qualita");
        }
    }
}
