using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class TitoliControlliPerCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GenerazioniTitoli",
                schema: "controlli",
                columns: table => new
                {
                    IdGenerazione = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    IdLottoAnthropic = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Modello = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Stato = table.Column<int>(type: "int", nullable: false),
                    NumeroControlli = table.Column<int>(type: "int", nullable: false),
                    NumeroRichieste = table.Column<int>(type: "int", nullable: false),
                    NumeroRiusciti = table.Column<int>(type: "int", nullable: false),
                    NumeroScartati = table.Column<int>(type: "int", nullable: false),
                    TokenIngresso = table.Column<int>(type: "int", nullable: true),
                    TokenUscita = table.Column<int>(type: "int", nullable: true),
                    CostoStimatoUsd = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    CostoUsd = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Esito = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    NomeUtente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataInvio = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataUltimoControllo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataFine = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenerazioniTitoli", x => x.IdGenerazione);
                });

            migrationBuilder.CreateTable(
                name: "GlossarioMatrici",
                schema: "controlli",
                columns: table => new
                {
                    IdGlossarioMatrice = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMatriceArcLab = table.Column<int>(type: "int", nullable: true),
                    NomeArcLab = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NomeCliente = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ParoleNelTitolo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Confermato = table.Column<bool>(type: "bit", nullable: false),
                    Origine = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdGenerazione = table.Column<int>(type: "int", nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlossarioMatrici", x => x.IdGlossarioMatrice);
                });

            migrationBuilder.CreateTable(
                name: "GlossarioParametri",
                schema: "controlli",
                columns: table => new
                {
                    IdGlossarioParametro = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdParametroArcLab = table.Column<int>(type: "int", nullable: false),
                    NomeArcLab = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NomeCliente = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Categoria = table.Column<byte>(type: "tinyint", nullable: false),
                    Priorita = table.Column<short>(type: "smallint", nullable: false),
                    Confermato = table.Column<bool>(type: "bit", nullable: false),
                    Origine = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdGenerazione = table.Column<int>(type: "int", nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlossarioParametri", x => x.IdGlossarioParametro);
                });

            migrationBuilder.CreateTable(
                name: "TitoliPerCliente",
                schema: "controlli",
                columns: table => new
                {
                    IdTitoloPerCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdControlloArcLab = table.Column<int>(type: "int", nullable: false),
                    TitoloCliente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Stile = table.Column<string>(type: "nchar(1)", fixedLength: true, maxLength: 1, nullable: true),
                    Confermato = table.Column<bool>(type: "bit", nullable: false),
                    Origine = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DataProposta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdGenerazione = table.Column<int>(type: "int", nullable: true),
                    TitoloArcLabAllaConferma = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AvvisiControlli = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdPropostaControllo = table.Column<int>(type: "int", nullable: true),
                    IdUtenteConferma = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteConferma = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataConferma = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TitoliPerCliente", x => x.IdTitoloPerCliente);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GenerazioniTitoli_Stato",
                schema: "controlli",
                table: "GenerazioniTitoli",
                column: "Stato");

            migrationBuilder.CreateIndex(
                name: "IX_GlossarioMatrici_IdMatriceArcLab",
                schema: "controlli",
                table: "GlossarioMatrici",
                column: "IdMatriceArcLab",
                unique: true,
                filter: "[IdMatriceArcLab] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GlossarioParametri_IdParametroArcLab",
                schema: "controlli",
                table: "GlossarioParametri",
                column: "IdParametroArcLab",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TitoliPerCliente_Confermato_Attivo",
                schema: "controlli",
                table: "TitoliPerCliente",
                columns: new[] { "Confermato", "Attivo" });

            migrationBuilder.CreateIndex(
                name: "IX_TitoliPerCliente_IdControlloArcLab",
                schema: "controlli",
                table: "TitoliPerCliente",
                column: "IdControlloArcLab",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GenerazioniTitoli",
                schema: "controlli");

            migrationBuilder.DropTable(
                name: "GlossarioMatrici",
                schema: "controlli");

            migrationBuilder.DropTable(
                name: "GlossarioParametri",
                schema: "controlli");

            migrationBuilder.DropTable(
                name: "TitoliPerCliente",
                schema: "controlli");
        }
    }
}
