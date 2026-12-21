using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class DirezioneOperatoriCosti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OperatoriCosti",
                schema: "dir",
                columns: table => new
                {
                    IdOperatoreCosti = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VoceCostoAzw = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CommesseAzw = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatoriCosti", x => x.IdOperatoreCosti);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OperatoriCosti_VoceCostoAzw",
                schema: "dir",
                table: "OperatoriCosti",
                column: "VoceCostoAzw",
                unique: true,
                filter: "[Attivo] = 1 AND [VoceCostoAzw] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OperatoriCosti",
                schema: "dir");
        }
    }
}
