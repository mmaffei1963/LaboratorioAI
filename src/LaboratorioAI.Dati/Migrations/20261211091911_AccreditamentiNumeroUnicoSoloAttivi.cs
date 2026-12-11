using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class AccreditamentiNumeroUnicoSoloAttivi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Accreditamenti_NumeroAccreditamento_Sede",
                schema: "labesterni",
                table: "Accreditamenti");

            migrationBuilder.CreateIndex(
                name: "IX_Accreditamenti_NumeroAccreditamento_Sede",
                schema: "labesterni",
                table: "Accreditamenti",
                columns: new[] { "NumeroAccreditamento", "Sede" },
                unique: true,
                filter: "[Attivo] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Accreditamenti_NumeroAccreditamento_Sede",
                schema: "labesterni",
                table: "Accreditamenti");

            migrationBuilder.CreateIndex(
                name: "IX_Accreditamenti_NumeroAccreditamento_Sede",
                schema: "labesterni",
                table: "Accreditamenti",
                columns: new[] { "NumeroAccreditamento", "Sede" },
                unique: true);
        }
    }
}
