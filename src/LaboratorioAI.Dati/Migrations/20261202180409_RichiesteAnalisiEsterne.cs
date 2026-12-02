using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class RichiesteAnalisiEsterne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RichiesteAnalisiEsterne",
                schema: "accettazione",
                columns: table => new
                {
                    IdRichiestaAnalisiEsterna = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anno = table.Column<int>(type: "int", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    DataRichiesta = table.Column<DateTime>(type: "date", nullable: false),
                    IdLabEsternoArcLab = table.Column<int>(type: "int", nullable: false),
                    NomeLaboratorio = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IndirizzoLaboratorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OffertaLaboratorio = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GiorniConsegna = table.Column<int>(type: "int", nullable: false),
                    EmailRisultati = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    MostraCliente = table.Column<bool>(type: "bit", nullable: false),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: true),
                    Cliente = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Insediamento = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IndirizzoInsediamento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NoteCommessa = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Stato = table.Column<int>(type: "int", nullable: false),
                    DataInvioLaboratorio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DestinatariLaboratorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataInvioCommessa = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataCommessaInserita = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NomeCommessaInserita = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    NomeUtente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RichiesteAnalisiEsterne", x => x.IdRichiestaAnalisiEsterna);
                });

            migrationBuilder.CreateTable(
                name: "CampioniRichiesteAnalisiEsterne",
                schema: "accettazione",
                columns: table => new
                {
                    IdCampioneRichiestaAnalisiEsterna = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRichiestaAnalisiEsterna = table.Column<int>(type: "int", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    IdCampioneArcLab = table.Column<int>(type: "int", nullable: true),
                    Protocollo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Denominazione = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DataRicevimento = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampioniRichiesteAnalisiEsterne", x => x.IdCampioneRichiestaAnalisiEsterna);
                    table.ForeignKey(
                        name: "FK_CampioniRichiesteAnalisiEsterne_RichiesteAnalisiEsterne_IdRichiestaAnalisiEsterna",
                        column: x => x.IdRichiestaAnalisiEsterna,
                        principalSchema: "accettazione",
                        principalTable: "RichiesteAnalisiEsterne",
                        principalColumn: "IdRichiestaAnalisiEsterna",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ParametriRichiesteAnalisiEsterne",
                schema: "accettazione",
                columns: table => new
                {
                    IdParametroRichiestaAnalisiEsterna = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRichiestaAnalisiEsterna = table.Column<int>(type: "int", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    IdMetodoArcLab = table.Column<int>(type: "int", nullable: true),
                    Parametro = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParametriRichiesteAnalisiEsterne", x => x.IdParametroRichiestaAnalisiEsterna);
                    table.ForeignKey(
                        name: "FK_ParametriRichiesteAnalisiEsterne_RichiesteAnalisiEsterne_IdRichiestaAnalisiEsterna",
                        column: x => x.IdRichiestaAnalisiEsterna,
                        principalSchema: "accettazione",
                        principalTable: "RichiesteAnalisiEsterne",
                        principalColumn: "IdRichiestaAnalisiEsterna",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CampioniRichiesteAnalisiEsterne_IdRichiestaAnalisiEsterna",
                schema: "accettazione",
                table: "CampioniRichiesteAnalisiEsterne",
                column: "IdRichiestaAnalisiEsterna");

            migrationBuilder.CreateIndex(
                name: "IX_ParametriRichiesteAnalisiEsterne_IdRichiestaAnalisiEsterna",
                schema: "accettazione",
                table: "ParametriRichiesteAnalisiEsterne",
                column: "IdRichiestaAnalisiEsterna");

            migrationBuilder.CreateIndex(
                name: "IX_RichiesteAnalisiEsterne_Anno_Numero",
                schema: "accettazione",
                table: "RichiesteAnalisiEsterne",
                columns: new[] { "Anno", "Numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampioniRichiesteAnalisiEsterne",
                schema: "accettazione");

            migrationBuilder.DropTable(
                name: "ParametriRichiesteAnalisiEsterne",
                schema: "accettazione");

            migrationBuilder.DropTable(
                name: "RichiesteAnalisiEsterne",
                schema: "accettazione");
        }
    }
}
