using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class NumeroRapportoUnivoco : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_TaratureIncubatori_NumeroRapporto",
                schema: "taratura",
                table: "TaratureIncubatori",
                column: "NumeroRapporto",
                unique: true,
                filter: "[NumeroRapporto] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TaratureBilance_NumeroRapporto",
                schema: "bilance",
                table: "TaratureBilance",
                column: "NumeroRapporto",
                unique: true,
                filter: "[NumeroRapporto] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Tarature_NumeroRapporto",
                schema: "taratura",
                table: "Tarature",
                column: "NumeroRapporto",
                unique: true,
                filter: "[NumeroRapporto] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Mappature_NumeroRapporto",
                schema: "taratura",
                table: "Mappature",
                column: "NumeroRapporto",
                unique: true,
                filter: "[NumeroRapporto] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaratureIncubatori_NumeroRapporto",
                schema: "taratura",
                table: "TaratureIncubatori");

            migrationBuilder.DropIndex(
                name: "IX_TaratureBilance_NumeroRapporto",
                schema: "bilance",
                table: "TaratureBilance");

            migrationBuilder.DropIndex(
                name: "IX_Tarature_NumeroRapporto",
                schema: "taratura",
                table: "Tarature");

            migrationBuilder.DropIndex(
                name: "IX_Mappature_NumeroRapporto",
                schema: "taratura",
                table: "Mappature");
        }
    }
}
