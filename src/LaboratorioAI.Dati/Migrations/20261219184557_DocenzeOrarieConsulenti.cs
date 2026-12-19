using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class DocenzeOrarieConsulenti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TariffaDocenzaAltro",
                schema: "provv",
                table: "ContrattiConsulenti",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TariffaDocenzaSicurezza",
                schema: "provv",
                table: "ContrattiConsulenti",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DocenzeOrarieRegistrate",
                schema: "provv",
                table: "AnniSpettanzeChiusi",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "DocenzeOrarieConsulenti",
                schema: "provv",
                columns: table => new
                {
                    IdDocenzaOraria = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdConsulentePercentuale = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateTime>(type: "date", nullable: false),
                    Corso = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Tariffa = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Annullata = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DataAnnullamento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnnullataDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MotivoAnnullamento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ModificatoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DataModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocenzeOrarieConsulenti", x => x.IdDocenzaOraria);
                    table.ForeignKey(
                        name: "FK_DocenzeOrarieConsulenti_ConsulentiPercentuale_IdConsulentePercentuale",
                        column: x => x.IdConsulentePercentuale,
                        principalSchema: "provv",
                        principalTable: "ConsulentiPercentuale",
                        principalColumn: "IdConsulentePercentuale",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocenzeOrarieConsulenti_IdConsulentePercentuale_Data",
                schema: "provv",
                table: "DocenzeOrarieConsulenti",
                columns: new[] { "IdConsulentePercentuale", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocenzeOrarieConsulenti",
                schema: "provv");

            migrationBuilder.DropColumn(
                name: "TariffaDocenzaAltro",
                schema: "provv",
                table: "ContrattiConsulenti");

            migrationBuilder.DropColumn(
                name: "TariffaDocenzaSicurezza",
                schema: "provv",
                table: "ContrattiConsulenti");

            migrationBuilder.DropColumn(
                name: "DocenzeOrarieRegistrate",
                schema: "provv",
                table: "AnniSpettanzeChiusi");
        }
    }
}
