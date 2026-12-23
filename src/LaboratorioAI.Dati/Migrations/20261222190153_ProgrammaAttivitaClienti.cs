using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ProgrammaAttivitaClienti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttivitaProgramma",
                schema: "clienti",
                columns: table => new
                {
                    IdAttivitaProgramma = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: true),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Anno = table.Column<int>(type: "int", nullable: false),
                    IdCommessaArcLab = table.Column<int>(type: "int", nullable: true),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    Descrizione = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    MesePrevisto = table.Column<byte>(type: "tinyint", nullable: true),
                    Stato = table.Column<byte>(type: "tinyint", nullable: false),
                    DataSvolta = table.Column<DateTime>(type: "date", nullable: true),
                    ConsulenteSvolta = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Origine = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteCreazione = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttivitaProgramma", x => x.IdAttivitaProgramma);
                });

            migrationBuilder.CreateTable(
                name: "ContattiClienti",
                schema: "clienti",
                columns: table => new
                {
                    IdContattoCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: true),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Ruolo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContattiClienti", x => x.IdContattoCliente);
                });

            migrationBuilder.CreateTable(
                name: "DatiClienti",
                schema: "clienti",
                columns: table => new
                {
                    IdDatiCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    NumeroLavoratori = table.Column<int>(type: "int", nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatiClienti", x => x.IdDatiCliente);
                });

            migrationBuilder.CreateTable(
                name: "ImpostazioniServizioCliente",
                schema: "clienti",
                columns: table => new
                {
                    IdImpostazioniServizioCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SopralluoghiAnno = table.Column<byte>(type: "tinyint", nullable: true),
                    RiunioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    ProvaEvacuazioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImpostazioniServizioCliente", x => x.IdImpostazioniServizioCliente);
                });

            migrationBuilder.CreateTable(
                name: "PrestazioniServizioArcLab",
                schema: "clienti",
                columns: table => new
                {
                    IdPrestazioneServizioArcLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPrestazione = table.Column<int>(type: "int", nullable: false),
                    IdCommessa = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: false),
                    IdTipoCommessa = table.Column<int>(type: "int", nullable: false),
                    IdTipoIncarico = table.Column<int>(type: "int", nullable: true),
                    DescrizioneIncarico = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataInizio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataFine = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataFattura = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DurataCommessa = table.Column<int>(type: "int", nullable: true),
                    DataPrevista = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdOrganicoResponsabile = table.Column<int>(type: "int", nullable: true),
                    Responsabile = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CommessaResponsabile = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CommessaChiusa = table.Column<bool>(type: "bit", nullable: false),
                    ScadenzaCommessa = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DataLettura = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrestazioniServizioArcLab", x => x.IdPrestazioneServizioArcLab);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttivitaProgramma_Anno",
                schema: "clienti",
                table: "AttivitaProgramma",
                column: "Anno");

            migrationBuilder.CreateIndex(
                name: "IX_AttivitaProgramma_IdClienteArcLab_Macrocategoria_Anno",
                schema: "clienti",
                table: "AttivitaProgramma",
                columns: new[] { "IdClienteArcLab", "Macrocategoria", "Anno" });

            migrationBuilder.CreateIndex(
                name: "IX_ContattiClienti_IdClienteArcLab",
                schema: "clienti",
                table: "ContattiClienti",
                column: "IdClienteArcLab");

            migrationBuilder.CreateIndex(
                name: "IX_DatiClienti_IdClienteArcLab",
                schema: "clienti",
                table: "DatiClienti",
                column: "IdClienteArcLab",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImpostazioniServizioCliente_IdClienteArcLab_Macrocategoria",
                schema: "clienti",
                table: "ImpostazioniServizioCliente",
                columns: new[] { "IdClienteArcLab", "Macrocategoria" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrestazioniServizioArcLab_IdCommessa",
                schema: "clienti",
                table: "PrestazioniServizioArcLab",
                column: "IdCommessa");

            migrationBuilder.CreateIndex(
                name: "IX_PrestazioniServizioArcLab_IdInsediamento",
                schema: "clienti",
                table: "PrestazioniServizioArcLab",
                column: "IdInsediamento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttivitaProgramma",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "ContattiClienti",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "DatiClienti",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "ImpostazioniServizioCliente",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "PrestazioniServizioArcLab",
                schema: "clienti");
        }
    }
}
