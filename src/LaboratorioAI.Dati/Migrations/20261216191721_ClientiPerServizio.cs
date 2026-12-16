using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ClientiPerServizio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Cap",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ClienteAttivo",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EmailCliente",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailSede",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NonInUso",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Provincia",
                schema: "clienti",
                table: "InsediamentiArcLab",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AbbinamentiMacrocategoria",
                schema: "clienti",
                columns: table => new
                {
                    IdAbbinamentoMacrocategoria = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Valore = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ParoleDescrizione = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbbinamentiMacrocategoria", x => x.IdAbbinamentoMacrocategoria);
                });

            migrationBuilder.CreateTable(
                name: "CommesseServizioArcLab",
                schema: "clienti",
                columns: table => new
                {
                    IdCommessaServizioArcLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCommessa = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: false),
                    IdTipoCommessa = table.Column<int>(type: "int", nullable: false),
                    IdTipoIncarico = table.Column<int>(type: "int", nullable: true),
                    DescrizioneIncarico = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataCommessa = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataScadenza = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Chiusa = table.Column<bool>(type: "bit", nullable: false),
                    UltimaPrestazione = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataLettura = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommesseServizioArcLab", x => x.IdCommessaServizioArcLab);
                });

            migrationBuilder.CreateTable(
                name: "ContattiArcLab",
                schema: "clienti",
                columns: table => new
                {
                    IdContattoArcLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdContatto = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Cognome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Mansione = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Cellulare = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataLettura = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContattiArcLab", x => x.IdContattoArcLab);
                });

            migrationBuilder.CreateTable(
                name: "InviiMacrosettoriAi",
                schema: "clienti",
                columns: table => new
                {
                    IdInvio = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdLottoAnthropic = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Modello = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Stato = table.Column<byte>(type: "tinyint", nullable: false),
                    NumeroClienti = table.Column<int>(type: "int", nullable: false),
                    NumeroRichieste = table.Column<int>(type: "int", nullable: false),
                    NumeroRiusciti = table.Column<int>(type: "int", nullable: false),
                    NumeroScartati = table.Column<int>(type: "int", nullable: false),
                    TokenIngresso = table.Column<int>(type: "int", nullable: true),
                    TokenUscita = table.Column<int>(type: "int", nullable: true),
                    CostoStimatoUsd = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    CostoUsd = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    Esito = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    NomeUtente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataInvio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimoControllo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataFine = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InviiMacrosettoriAi", x => x.IdInvio);
                });

            migrationBuilder.CreateTable(
                name: "Macrosettori",
                schema: "clienti",
                columns: table => new
                {
                    IdMacrosettore = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Parole = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Macrosettori", x => x.IdMacrosettore);
                });

            migrationBuilder.CreateTable(
                name: "Settori",
                schema: "clienti",
                columns: table => new
                {
                    IdSettore = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMacrosettore = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdPacchettoConsulenza = table.Column<int>(type: "int", nullable: true),
                    Parole = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settori", x => x.IdSettore);
                    table.ForeignKey(
                        name: "FK_Settori_Macrosettori_IdMacrosettore",
                        column: x => x.IdMacrosettore,
                        principalSchema: "clienti",
                        principalTable: "Macrosettori",
                        principalColumn: "IdMacrosettore",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MacrosettoriClienti",
                schema: "clienti",
                columns: table => new
                {
                    IdMacrosettoreCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdMacrosettore = table.Column<int>(type: "int", nullable: false),
                    IdSettore = table.Column<int>(type: "int", nullable: true),
                    Principale = table.Column<bool>(type: "bit", nullable: false),
                    Confermato = table.Column<bool>(type: "bit", nullable: false),
                    Origine = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Sicurezza = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Motivazione = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdInvio = table.Column<int>(type: "int", nullable: true),
                    DataProposta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdUtenteConferma = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteConferma = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataConferma = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MacrosettoriClienti", x => x.IdMacrosettoreCliente);
                    table.ForeignKey(
                        name: "FK_MacrosettoriClienti_Macrosettori_IdMacrosettore",
                        column: x => x.IdMacrosettore,
                        principalSchema: "clienti",
                        principalTable: "Macrosettori",
                        principalColumn: "IdMacrosettore",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MacrosettoriClienti_Settori_IdSettore",
                        column: x => x.IdSettore,
                        principalSchema: "clienti",
                        principalTable: "Settori",
                        principalColumn: "IdSettore",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AbbinamentiMacrocategoria_Tipo_Valore",
                schema: "clienti",
                table: "AbbinamentiMacrocategoria",
                columns: new[] { "Tipo", "Valore" });

            migrationBuilder.CreateIndex(
                name: "IX_CommesseServizioArcLab_IdInsediamento",
                schema: "clienti",
                table: "CommesseServizioArcLab",
                column: "IdInsediamento");

            migrationBuilder.CreateIndex(
                name: "IX_ContattiArcLab_IdInsediamento",
                schema: "clienti",
                table: "ContattiArcLab",
                column: "IdInsediamento");

            migrationBuilder.CreateIndex(
                name: "IX_Macrosettori_Nome",
                schema: "clienti",
                table: "Macrosettori",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MacrosettoriClienti_IdClienteArcLab_IdMacrosettore",
                schema: "clienti",
                table: "MacrosettoriClienti",
                columns: new[] { "IdClienteArcLab", "IdMacrosettore" },
                unique: true,
                filter: "[Attivo] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MacrosettoriClienti_IdMacrosettore",
                schema: "clienti",
                table: "MacrosettoriClienti",
                column: "IdMacrosettore");

            migrationBuilder.CreateIndex(
                name: "IX_MacrosettoriClienti_IdSettore",
                schema: "clienti",
                table: "MacrosettoriClienti",
                column: "IdSettore");

            migrationBuilder.CreateIndex(
                name: "IX_MacrosettoriClienti_UnPrincipale",
                schema: "clienti",
                table: "MacrosettoriClienti",
                column: "IdClienteArcLab",
                unique: true,
                filter: "[Attivo] = 1 AND [Principale] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Settori_IdMacrosettore_Nome",
                schema: "clienti",
                table: "Settori",
                columns: new[] { "IdMacrosettore", "Nome" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AbbinamentiMacrocategoria",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "CommesseServizioArcLab",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "ContattiArcLab",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "InviiMacrosettoriAi",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "MacrosettoriClienti",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "Settori",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "Macrosettori",
                schema: "clienti");

            migrationBuilder.DropColumn(
                name: "Cap",
                schema: "clienti",
                table: "InsediamentiArcLab");

            migrationBuilder.DropColumn(
                name: "ClienteAttivo",
                schema: "clienti",
                table: "InsediamentiArcLab");

            migrationBuilder.DropColumn(
                name: "EmailCliente",
                schema: "clienti",
                table: "InsediamentiArcLab");

            migrationBuilder.DropColumn(
                name: "EmailSede",
                schema: "clienti",
                table: "InsediamentiArcLab");

            migrationBuilder.DropColumn(
                name: "NonInUso",
                schema: "clienti",
                table: "InsediamentiArcLab");

            migrationBuilder.DropColumn(
                name: "Provincia",
                schema: "clienti",
                table: "InsediamentiArcLab");
        }
    }
}
