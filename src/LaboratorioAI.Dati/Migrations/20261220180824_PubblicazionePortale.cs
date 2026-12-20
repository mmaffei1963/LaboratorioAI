using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class PubblicazionePortale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PubblicazioniOrdini",
                schema: "portale",
                columns: table => new
                {
                    IdPubblicazioneOrdine = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdLotto = table.Column<int>(type: "int", nullable: false),
                    Versione = table.Column<int>(type: "int", nullable: false),
                    CodLotto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: true),
                    Cliente = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DataRicezione = table.Column<DateTime>(type: "date", nullable: true),
                    NumeroCampioni = table.Column<int>(type: "int", nullable: false),
                    ImprontaDati = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    HashPdf = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    PercorsoFile = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NomeFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    PubblicatoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataPubblicazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ritirato = table.Column<bool>(type: "bit", nullable: false),
                    RitiratoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataRitiro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRitiro = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PubblicazioniOrdini", x => x.IdPubblicazioneOrdine);
                });

            migrationBuilder.CreateTable(
                name: "SezioniPortale",
                schema: "portale",
                columns: table => new
                {
                    IdSezionePortale = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codice = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Stato = table.Column<byte>(type: "tinyint", nullable: false),
                    OrdiniManuali = table.Column<bool>(type: "bit", nullable: false),
                    ModificatoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataModifica = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SezioniPortale", x => x.IdSezionePortale);
                });

            migrationBuilder.CreateTable(
                name: "ClientiProvaPortale",
                schema: "portale",
                columns: table => new
                {
                    IdClienteProvaPortale = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdSezionePortale = table.Column<int>(type: "int", nullable: false),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    RagioneSociale = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    AggiuntoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataAggiunta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RimossoDa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataRimozione = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientiProvaPortale", x => x.IdClienteProvaPortale);
                    table.ForeignKey(
                        name: "FK_ClientiProvaPortale_SezioniPortale_IdSezionePortale",
                        column: x => x.IdSezionePortale,
                        principalSchema: "portale",
                        principalTable: "SezioniPortale",
                        principalColumn: "IdSezionePortale",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "portale",
                table: "SezioniPortale",
                columns: new[] { "IdSezionePortale", "Codice", "DataModifica", "ModificatoDa", "OrdiniManuali", "Stato" },
                values: new object[,]
                {
                    { 1, "campioni", null, null, false, (byte)2 },
                    { 2, "offerte", null, null, false, (byte)2 },
                    { 3, "ordini", null, null, true, (byte)2 },
                    { 4, "documenti", null, null, false, (byte)2 },
                    { 5, "condizioni", null, null, false, (byte)2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClientiProvaPortale_IdSezionePortale_IdClienteArcLab",
                schema: "portale",
                table: "ClientiProvaPortale",
                columns: new[] { "IdSezionePortale", "IdClienteArcLab" },
                unique: true,
                filter: "[Attivo] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PubblicazioniOrdini_IdClienteArcLab",
                schema: "portale",
                table: "PubblicazioniOrdini",
                column: "IdClienteArcLab");

            migrationBuilder.CreateIndex(
                name: "IX_PubblicazioniOrdini_IdLotto_Versione",
                schema: "portale",
                table: "PubblicazioniOrdini",
                columns: new[] { "IdLotto", "Versione" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SezioniPortale_Codice",
                schema: "portale",
                table: "SezioniPortale",
                column: "Codice",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClientiProvaPortale",
                schema: "portale");

            migrationBuilder.DropTable(
                name: "PubblicazioniOrdini",
                schema: "portale");

            migrationBuilder.DropTable(
                name: "SezioniPortale",
                schema: "portale");
        }
    }
}
