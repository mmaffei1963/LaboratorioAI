using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class QuoteEsterneControlli : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LaboratoriEsterniFornitori",
                schema: "dir",
                columns: table => new
                {
                    IdLaboratorioEsternoFornitore = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdLabEsternoArcLab = table.Column<int>(type: "int", nullable: true),
                    NomeLaboratorio = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CodiceFornitoreAzw = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NomeFornitore = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DaVerificare = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaboratoriEsterniFornitori", x => x.IdLaboratorioEsternoFornitore);
                });

            migrationBuilder.CreateTable(
                name: "QuoteEsterneControlli",
                schema: "dir",
                columns: table => new
                {
                    IdQuotaEsternaControllo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdControlloArcLab = table.Column<int>(type: "int", nullable: false),
                    NomeControllo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ValidaDal = table.Column<DateTime>(type: "date", nullable: false),
                    ValidaAl = table.Column<DateTime>(type: "date", nullable: true),
                    QuotaEsterna = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    QuotaCalcolata = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    PrezzoListino = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    NumeroMetodi = table.Column<int>(type: "int", nullable: false),
                    MetodiSenzaPrezzo = table.Column<int>(type: "int", nullable: false),
                    ImprontaMetodi = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Origine = table.Column<byte>(type: "tinyint", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Decaduta = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteEsterneControlli", x => x.IdQuotaEsternaControllo);
                });

            migrationBuilder.CreateTable(
                name: "QuoteEsterneControlliLab",
                schema: "dir",
                columns: table => new
                {
                    IdQuotaEsternaControlloLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdQuotaEsternaControllo = table.Column<int>(type: "int", nullable: false),
                    IdLabEsternoArcLab = table.Column<int>(type: "int", nullable: false),
                    NomeLaboratorio = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quota = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteEsterneControlliLab", x => x.IdQuotaEsternaControlloLab);
                    table.ForeignKey(
                        name: "FK_QuoteEsterneControlliLab_QuoteEsterneControlli_IdQuotaEsternaControllo",
                        column: x => x.IdQuotaEsternaControllo,
                        principalSchema: "dir",
                        principalTable: "QuoteEsterneControlli",
                        principalColumn: "IdQuotaEsternaControllo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoriEsterniFornitori_CodiceFornitoreAzw",
                schema: "dir",
                table: "LaboratoriEsterniFornitori",
                column: "CodiceFornitoreAzw");

            migrationBuilder.CreateIndex(
                name: "IX_LaboratoriEsterniFornitori_IdLabEsternoArcLab",
                schema: "dir",
                table: "LaboratoriEsterniFornitori",
                column: "IdLabEsternoArcLab");

            migrationBuilder.CreateIndex(
                name: "IX_QuoteEsterneControlli_IdControlloArcLab_ValidaDal",
                schema: "dir",
                table: "QuoteEsterneControlli",
                columns: new[] { "IdControlloArcLab", "ValidaDal" });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteEsterneControlliLab_IdQuotaEsternaControllo",
                schema: "dir",
                table: "QuoteEsterneControlliLab",
                column: "IdQuotaEsternaControllo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LaboratoriEsterniFornitori",
                schema: "dir");

            migrationBuilder.DropTable(
                name: "QuoteEsterneControlliLab",
                schema: "dir");

            migrationBuilder.DropTable(
                name: "QuoteEsterneControlli",
                schema: "dir");
        }
    }
}
