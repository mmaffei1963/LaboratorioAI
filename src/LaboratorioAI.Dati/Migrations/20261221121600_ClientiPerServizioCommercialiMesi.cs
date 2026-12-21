using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ClientiPerServizioCommercialiMesi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssegnazioniCommerciale",
                schema: "clienti",
                columns: table => new
                {
                    IdAssegnazioneCommerciale = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    CodiceVenditore = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Attiva = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssegnazioniCommerciale", x => x.IdAssegnazioneCommerciale);
                });

            migrationBuilder.CreateTable(
                name: "MesiLavorazione",
                schema: "clienti",
                columns: table => new
                {
                    IdMeseLavorazione = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Anno = table.Column<int>(type: "int", nullable: false),
                    Mese = table.Column<byte>(type: "tinyint", nullable: true),
                    IdUtenteModifica = table.Column<int>(type: "int", nullable: true),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MesiLavorazione", x => x.IdMeseLavorazione);
                });

            migrationBuilder.CreateTable(
                name: "NomiCommerciali",
                schema: "clienti",
                columns: table => new
                {
                    IdNomeCommerciale = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodiceVenditore = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NomeDaMostrare = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NomiCommerciali", x => x.IdNomeCommerciale);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssegnazioniCommerciale_IdClienteArcLab",
                schema: "clienti",
                table: "AssegnazioniCommerciale",
                column: "IdClienteArcLab",
                unique: true,
                filter: "[Attiva] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MesiLavorazione_Anno",
                schema: "clienti",
                table: "MesiLavorazione",
                column: "Anno");

            migrationBuilder.CreateIndex(
                name: "IX_MesiLavorazione_IdClienteArcLab_Macrocategoria_Anno",
                schema: "clienti",
                table: "MesiLavorazione",
                columns: new[] { "IdClienteArcLab", "Macrocategoria", "Anno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NomiCommerciali_CodiceVenditore",
                schema: "clienti",
                table: "NomiCommerciali",
                column: "CodiceVenditore",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssegnazioniCommerciale",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "MesiLavorazione",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "NomiCommerciali",
                schema: "clienti");
        }
    }
}
