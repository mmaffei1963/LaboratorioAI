using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ValutazioniSpecifiche : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TipiValutazione",
                schema: "clienti",
                columns: table => new
                {
                    IdTipoValutazione = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PeriodicitaAnni = table.Column<int>(type: "int", nullable: true),
                    Parole = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IdTipoIncaricoArcLab = table.Column<int>(type: "int", nullable: true),
                    Dvr = table.Column<bool>(type: "bit", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipiValutazione", x => x.IdTipoValutazione);
                });

            migrationBuilder.CreateTable(
                name: "ValutazioniCliente",
                schema: "clienti",
                columns: table => new
                {
                    IdValutazioneCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdTipoValutazione = table.Column<int>(type: "int", nullable: false),
                    DataManuale = table.Column<DateTime>(type: "date", nullable: true),
                    CompresaNelDvr = table.Column<bool>(type: "bit", nullable: false),
                    NonDovuta = table.Column<bool>(type: "bit", nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValutazioniCliente", x => x.IdValutazioneCliente);
                    table.ForeignKey(
                        name: "FK_ValutazioniCliente_TipiValutazione_IdTipoValutazione",
                        column: x => x.IdTipoValutazione,
                        principalSchema: "clienti",
                        principalTable: "TipiValutazione",
                        principalColumn: "IdTipoValutazione",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TipiValutazione_Nome",
                schema: "clienti",
                table: "TipiValutazione",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValutazioniCliente_IdClienteArcLab_IdTipoValutazione",
                schema: "clienti",
                table: "ValutazioniCliente",
                columns: new[] { "IdClienteArcLab", "IdTipoValutazione" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValutazioniCliente_IdTipoValutazione",
                schema: "clienti",
                table: "ValutazioniCliente",
                column: "IdTipoValutazione");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ValutazioniCliente",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "TipiValutazione",
                schema: "clienti");
        }
    }
}
