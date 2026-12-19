using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class NomiConsulenti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NomiConsulenti",
                schema: "clienti",
                columns: table => new
                {
                    IdNomeConsulente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodiceCommessaAzw = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NomeDaMostrare = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NonConsulente = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Attivo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NomiConsulenti", x => x.IdNomeConsulente);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NomiConsulenti_CodiceCommessaAzw",
                schema: "clienti",
                table: "NomiConsulenti",
                column: "CodiceCommessaAzw",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NomiConsulenti",
                schema: "clienti");
        }
    }
}
