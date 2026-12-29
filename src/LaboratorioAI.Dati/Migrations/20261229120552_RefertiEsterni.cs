using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class RefertiEsterni : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "esterni");

            migrationBuilder.AddColumn<string>(
                name: "DominiMittente",
                schema: "accettazione",
                table: "ContattiLaboratoriEsterni",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GiorniSogliaRitardo",
                schema: "accettazione",
                table: "ContattiLaboratoriEsterni",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LettureCasella",
                schema: "esterni",
                columns: table => new
                {
                    IdLetturaCasella = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Casella = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SegnalibroDelta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DataUltimaLettura = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MessaggiUltimaLettura = table.Column<int>(type: "int", nullable: false),
                    DataUltimoErrore = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoErrore = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LettureCasella", x => x.IdLetturaCasella);
                });

            migrationBuilder.CreateTable(
                name: "MessaggiPosta",
                schema: "esterni",
                columns: table => new
                {
                    IdMessaggioPosta = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Origine = table.Column<int>(type: "int", nullable: false),
                    IdGraph = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    InternetMessageId = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Mittente = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    DominioMittente = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Oggetto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataRicezione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataLettura = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    IdLabEsternoArcLab = table.Column<int>(type: "int", nullable: true),
                    NomeLaboratorio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Esito = table.Column<int>(type: "int", nullable: false),
                    Messaggio = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NomeFileOrigine = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    PercorsoEmail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImprontaEmail = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    IdUtente = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessaggiPosta", x => x.IdMessaggioPosta);
                });

            migrationBuilder.CreateTable(
                name: "Referti",
                schema: "esterni",
                columns: table => new
                {
                    IdRefertoEsterno = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMessaggioPosta = table.Column<int>(type: "int", nullable: false),
                    IdLabEsternoArcLab = table.Column<int>(type: "int", nullable: true),
                    NomeLaboratorio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NumeroRapporto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataEmissione = table.Column<DateTime>(type: "date", nullable: true),
                    DataArrivo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    PercorsoFile = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Dimensione = table.Column<long>(type: "bigint", nullable: false),
                    ImprontaSha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    FirmatoP7m = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Stato = table.Column<int>(type: "int", nullable: false),
                    IdRefertoSostituito = table.Column<int>(type: "int", nullable: true),
                    IdRefertoOriginale = table.Column<int>(type: "int", nullable: true),
                    RegolaUsata = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Annullato = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DataAnnullamento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdUtenteAnnullamento = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteAnnullamento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MotivoAnnullamento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Referti", x => x.IdRefertoEsterno);
                    table.ForeignKey(
                        name: "FK_Referti_MessaggiPosta_IdMessaggioPosta",
                        column: x => x.IdMessaggioPosta,
                        principalSchema: "esterni",
                        principalTable: "MessaggiPosta",
                        principalColumn: "IdMessaggioPosta",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Referti_Referti_IdRefertoOriginale",
                        column: x => x.IdRefertoOriginale,
                        principalSchema: "esterni",
                        principalTable: "Referti",
                        principalColumn: "IdRefertoEsterno",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Referti_Referti_IdRefertoSostituito",
                        column: x => x.IdRefertoSostituito,
                        principalSchema: "esterni",
                        principalTable: "Referti",
                        principalColumn: "IdRefertoEsterno",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AbbinamentiReferti",
                schema: "esterni",
                columns: table => new
                {
                    IdAbbinamentoReferto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRefertoEsterno = table.Column<int>(type: "int", nullable: false),
                    IdCampioneArcLab = table.Column<int>(type: "int", nullable: false),
                    NumeroCampione = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IdInvioLaboratorioEsterno = table.Column<int>(type: "int", nullable: true),
                    Manuale = table.Column<bool>(type: "bit", nullable: false),
                    Certo = table.Column<bool>(type: "bit", nullable: false),
                    DoveTrovato = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataAbbinamento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    NomeUtente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Annullato = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DataAnnullamento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdUtenteAnnullamento = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteAnnullamento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MotivoAnnullamento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbbinamentiReferti", x => x.IdAbbinamentoReferto);
                    table.ForeignKey(
                        name: "FK_AbbinamentiReferti_InviiLaboratoriEsterni_IdInvioLaboratorioEsterno",
                        column: x => x.IdInvioLaboratorioEsterno,
                        principalSchema: "accettazione",
                        principalTable: "InviiLaboratoriEsterni",
                        principalColumn: "IdInvioLaboratorioEsterno",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AbbinamentiReferti_Referti_IdRefertoEsterno",
                        column: x => x.IdRefertoEsterno,
                        principalSchema: "esterni",
                        principalTable: "Referti",
                        principalColumn: "IdRefertoEsterno",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AbbinamentiReferti_IdCampioneArcLab",
                schema: "esterni",
                table: "AbbinamentiReferti",
                column: "IdCampioneArcLab");

            migrationBuilder.CreateIndex(
                name: "IX_AbbinamentiReferti_IdInvioLaboratorioEsterno",
                schema: "esterni",
                table: "AbbinamentiReferti",
                column: "IdInvioLaboratorioEsterno");

            migrationBuilder.CreateIndex(
                name: "IX_AbbinamentiReferti_IdRefertoEsterno_IdCampioneArcLab",
                schema: "esterni",
                table: "AbbinamentiReferti",
                columns: new[] { "IdRefertoEsterno", "IdCampioneArcLab" },
                unique: true,
                filter: "[Annullato] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LettureCasella_Casella",
                schema: "esterni",
                table: "LettureCasella",
                column: "Casella",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessaggiPosta_IdLabEsternoArcLab_DataRicezione",
                schema: "esterni",
                table: "MessaggiPosta",
                columns: new[] { "IdLabEsternoArcLab", "DataRicezione" });

            migrationBuilder.CreateIndex(
                name: "IX_MessaggiPosta_ImprontaEmail",
                schema: "esterni",
                table: "MessaggiPosta",
                column: "ImprontaEmail");

            migrationBuilder.CreateIndex(
                name: "IX_MessaggiPosta_InternetMessageId",
                schema: "esterni",
                table: "MessaggiPosta",
                column: "InternetMessageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Referti_IdLabEsternoArcLab_NumeroRapporto",
                schema: "esterni",
                table: "Referti",
                columns: new[] { "IdLabEsternoArcLab", "NumeroRapporto" });

            migrationBuilder.CreateIndex(
                name: "IX_Referti_IdMessaggioPosta",
                schema: "esterni",
                table: "Referti",
                column: "IdMessaggioPosta");

            migrationBuilder.CreateIndex(
                name: "IX_Referti_IdRefertoOriginale",
                schema: "esterni",
                table: "Referti",
                column: "IdRefertoOriginale");

            migrationBuilder.CreateIndex(
                name: "IX_Referti_IdRefertoSostituito",
                schema: "esterni",
                table: "Referti",
                column: "IdRefertoSostituito");

            migrationBuilder.CreateIndex(
                name: "IX_Referti_ImprontaSha256",
                schema: "esterni",
                table: "Referti",
                column: "ImprontaSha256");

            migrationBuilder.CreateIndex(
                name: "IX_Referti_Stato_DataArrivo",
                schema: "esterni",
                table: "Referti",
                columns: new[] { "Stato", "DataArrivo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AbbinamentiReferti",
                schema: "esterni");

            migrationBuilder.DropTable(
                name: "LettureCasella",
                schema: "esterni");

            migrationBuilder.DropTable(
                name: "Referti",
                schema: "esterni");

            migrationBuilder.DropTable(
                name: "MessaggiPosta",
                schema: "esterni");

            migrationBuilder.DropColumn(
                name: "DominiMittente",
                schema: "accettazione",
                table: "ContattiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "GiorniSogliaRitardo",
                schema: "accettazione",
                table: "ContattiLaboratoriEsterni");
        }
    }
}
