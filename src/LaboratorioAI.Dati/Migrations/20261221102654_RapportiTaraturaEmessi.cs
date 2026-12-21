using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class RapportiTaraturaEmessi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RapportiEmessi",
                schema: "tarature",
                columns: table => new
                {
                    IdRapportoEmesso = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Modulo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdTaratura = table.Column<int>(type: "int", nullable: false),
                    NumeroRapporto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Revisione = table.Column<int>(type: "int", nullable: false),
                    IdRapportoSostituito = table.Column<int>(type: "int", nullable: true),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Stato = table.Column<byte>(type: "tinyint", nullable: false),
                    Conforme = table.Column<bool>(type: "bit", nullable: true),
                    PdfContenuto = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    NomeFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    HashPdf = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    ImprontaDati = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    EmessoDa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    DataEmissione = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RapportiEmessi", x => x.IdRapportoEmesso);
                    table.ForeignKey(
                        name: "FK_RapportiEmessi_RapportiEmessi_IdRapportoSostituito",
                        column: x => x.IdRapportoSostituito,
                        principalSchema: "tarature",
                        principalTable: "RapportiEmessi",
                        principalColumn: "IdRapportoEmesso",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RapportiEmessi_IdRapportoSostituito",
                schema: "tarature",
                table: "RapportiEmessi",
                column: "IdRapportoSostituito");

            migrationBuilder.CreateIndex(
                name: "IX_RapportiEmessi_Modulo_IdTaratura_Revisione",
                schema: "tarature",
                table: "RapportiEmessi",
                columns: new[] { "Modulo", "IdTaratura", "Revisione" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RapportiEmessi_NumeroRapporto",
                schema: "tarature",
                table: "RapportiEmessi",
                column: "NumeroRapporto");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RapportiEmessi",
                schema: "tarature");
        }
    }
}
