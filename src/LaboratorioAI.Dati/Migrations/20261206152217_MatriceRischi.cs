using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class MatriceRischi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "qualita");

            migrationBuilder.CreateTable(
                name: "AreeCompetenzaPt",
                schema: "qualita",
                columns: table => new
                {
                    IdAreaCompetenzaPt = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Procedimento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Metodi = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Frequenza = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Attiva = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AreeCompetenzaPt", x => x.IdAreaCompetenzaPt);
                });

            migrationBuilder.CreateTable(
                name: "RevisioniMatriceRischi",
                schema: "qualita",
                columns: table => new
                {
                    IdRevisioneMatriceRischi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Titolo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DataRiesame = table.Column<DateTime>(type: "date", nullable: false),
                    Stato = table.Column<int>(type: "int", nullable: false),
                    Importata = table.Column<bool>(type: "bit", nullable: false),
                    DataApprovazione = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovataDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CreataDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevisioniMatriceRischi", x => x.IdRevisioneMatriceRischi);
                });

            migrationBuilder.CreateTable(
                name: "SchedeRischioMetodo",
                schema: "qualita",
                columns: table => new
                {
                    IdSchedaRischioMetodo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codice = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Matrice = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Reparto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Settore = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Qualitativo = table.Column<bool>(type: "bit", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Attiva = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchedeRischioMetodo", x => x.IdSchedaRischioMetodo);
                });

            migrationBuilder.CreateTable(
                name: "DicitureRdpSchede",
                schema: "qualita",
                columns: table => new
                {
                    IdDicituraRdpScheda = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRevisioneMatriceRischi = table.Column<int>(type: "int", nullable: false),
                    IdSchedaRischioMetodo = table.Column<int>(type: "int", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Testo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Verificata = table.Column<bool>(type: "bit", nullable: false),
                    Attiva = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DicitureRdpSchede", x => x.IdDicituraRdpScheda);
                    table.ForeignKey(
                        name: "FK_DicitureRdpSchede_RevisioniMatriceRischi_IdRevisioneMatriceRischi",
                        column: x => x.IdRevisioneMatriceRischi,
                        principalSchema: "qualita",
                        principalTable: "RevisioniMatriceRischi",
                        principalColumn: "IdRevisioneMatriceRischi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DicitureRdpSchede_SchedeRischioMetodo_IdSchedaRischioMetodo",
                        column: x => x.IdSchedaRischioMetodo,
                        principalSchema: "qualita",
                        principalTable: "SchedeRischioMetodo",
                        principalColumn: "IdSchedaRischioMetodo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchedeRischioMetodiArcLab",
                schema: "qualita",
                columns: table => new
                {
                    IdSchedaRischioMetodoArcLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdSchedaRischioMetodo = table.Column<int>(type: "int", nullable: false),
                    IdMetodoArcLab = table.Column<int>(type: "int", nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchedeRischioMetodiArcLab", x => x.IdSchedaRischioMetodoArcLab);
                    table.ForeignKey(
                        name: "FK_SchedeRischioMetodiArcLab_SchedeRischioMetodo_IdSchedaRischioMetodo",
                        column: x => x.IdSchedaRischioMetodo,
                        principalSchema: "qualita",
                        principalTable: "SchedeRischioMetodo",
                        principalColumn: "IdSchedaRischioMetodo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ValutazioniSchedeRischio",
                schema: "qualita",
                columns: table => new
                {
                    IdValutazioneSchedaRischio = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRevisioneMatriceRischi = table.Column<int>(type: "int", nullable: false),
                    IdSchedaRischioMetodo = table.Column<int>(type: "int", nullable: false),
                    Riferibilita = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Stabilita = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RichiesteClienti = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisponibilitaPt = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdoneitaPt = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Documentazione = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Decisione = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NumeroAreaCompetenza = table.Column<int>(type: "int", nullable: true),
                    NcClienti = table.Column<int>(type: "int", nullable: false),
                    ValutazioneComplessiva = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModificataDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValutazioniSchedeRischio", x => x.IdValutazioneSchedaRischio);
                    table.ForeignKey(
                        name: "FK_ValutazioniSchedeRischio_RevisioniMatriceRischi_IdRevisioneMatriceRischi",
                        column: x => x.IdRevisioneMatriceRischi,
                        principalSchema: "qualita",
                        principalTable: "RevisioniMatriceRischi",
                        principalColumn: "IdRevisioneMatriceRischi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ValutazioniSchedeRischio_SchedeRischioMetodo_IdSchedaRischioMetodo",
                        column: x => x.IdSchedaRischioMetodo,
                        principalSchema: "qualita",
                        principalTable: "SchedeRischioMetodo",
                        principalColumn: "IdSchedaRischioMetodo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VociMatriceRischi",
                schema: "qualita",
                columns: table => new
                {
                    IdVoceMatriceRischi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRevisioneMatriceRischi = table.Column<int>(type: "int", nullable: false),
                    IdSchedaRischioMetodo = table.Column<int>(type: "int", nullable: false),
                    Aspetto = table.Column<int>(type: "int", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Opportunita = table.Column<bool>(type: "bit", nullable: false),
                    Contesto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DescrizioneRischio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DettaglioProposto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Dettaglio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProbabilitaProposta = table.Column<int>(type: "int", nullable: true),
                    Probabilita = table.Column<int>(type: "int", nullable: false),
                    Gravita = table.Column<int>(type: "int", nullable: false),
                    Azioni = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DatiCalcolatiJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModificataDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VociMatriceRischi", x => x.IdVoceMatriceRischi);
                    table.ForeignKey(
                        name: "FK_VociMatriceRischi_RevisioniMatriceRischi_IdRevisioneMatriceRischi",
                        column: x => x.IdRevisioneMatriceRischi,
                        principalSchema: "qualita",
                        principalTable: "RevisioniMatriceRischi",
                        principalColumn: "IdRevisioneMatriceRischi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VociMatriceRischi_SchedeRischioMetodo_IdSchedaRischioMetodo",
                        column: x => x.IdSchedaRischioMetodo,
                        principalSchema: "qualita",
                        principalTable: "SchedeRischioMetodo",
                        principalColumn: "IdSchedaRischioMetodo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DicitureRdpSchede_IdRevisioneMatriceRischi_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "DicitureRdpSchede",
                columns: new[] { "IdRevisioneMatriceRischi", "IdSchedaRischioMetodo" });

            migrationBuilder.CreateIndex(
                name: "IX_DicitureRdpSchede_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "DicitureRdpSchede",
                column: "IdSchedaRischioMetodo");

            migrationBuilder.CreateIndex(
                name: "IX_SchedeRischioMetodiArcLab_IdSchedaRischioMetodo_IdMetodoArcLab",
                schema: "qualita",
                table: "SchedeRischioMetodiArcLab",
                columns: new[] { "IdSchedaRischioMetodo", "IdMetodoArcLab" });

            migrationBuilder.CreateIndex(
                name: "IX_SchedeRischioMetodo_Codice",
                schema: "qualita",
                table: "SchedeRischioMetodo",
                column: "Codice",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValutazioniSchedeRischio_IdRevisioneMatriceRischi_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "ValutazioniSchedeRischio",
                columns: new[] { "IdRevisioneMatriceRischi", "IdSchedaRischioMetodo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValutazioniSchedeRischio_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "ValutazioniSchedeRischio",
                column: "IdSchedaRischioMetodo");

            migrationBuilder.CreateIndex(
                name: "IX_VociMatriceRischi_IdRevisioneMatriceRischi_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "VociMatriceRischi",
                columns: new[] { "IdRevisioneMatriceRischi", "IdSchedaRischioMetodo" });

            migrationBuilder.CreateIndex(
                name: "IX_VociMatriceRischi_IdSchedaRischioMetodo",
                schema: "qualita",
                table: "VociMatriceRischi",
                column: "IdSchedaRischioMetodo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AreeCompetenzaPt",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "DicitureRdpSchede",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "SchedeRischioMetodiArcLab",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "ValutazioniSchedeRischio",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "VociMatriceRischi",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "RevisioniMatriceRischi",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "SchedeRischioMetodo",
                schema: "qualita");
        }
    }
}
