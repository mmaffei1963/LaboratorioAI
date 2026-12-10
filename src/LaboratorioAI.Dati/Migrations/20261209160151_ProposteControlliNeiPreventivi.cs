using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ProposteControlliNeiPreventivi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DataVersioneProposta",
                schema: "preventivi",
                table: "Righe",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataAbbinamento",
                schema: "controlli",
                table: "Proposte",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdControlloArcLab",
                schema: "controlli",
                table: "Proposte",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUtenteAbbinamento",
                schema: "controlli",
                table: "Proposte",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Righe_IdPropostaControllo",
                schema: "preventivi",
                table: "Righe",
                column: "IdPropostaControllo");

            migrationBuilder.CreateIndex(
                name: "IX_Proposte_IdControlloArcLab",
                schema: "controlli",
                table: "Proposte",
                column: "IdControlloArcLab");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Righe_IdPropostaControllo",
                schema: "preventivi",
                table: "Righe");

            migrationBuilder.DropIndex(
                name: "IX_Proposte_IdControlloArcLab",
                schema: "controlli",
                table: "Proposte");

            migrationBuilder.DropColumn(
                name: "DataVersioneProposta",
                schema: "preventivi",
                table: "Righe");

            migrationBuilder.DropColumn(
                name: "DataAbbinamento",
                schema: "controlli",
                table: "Proposte");

            migrationBuilder.DropColumn(
                name: "IdControlloArcLab",
                schema: "controlli",
                table: "Proposte");

            migrationBuilder.DropColumn(
                name: "IdUtenteAbbinamento",
                schema: "controlli",
                table: "Proposte");
        }
    }
}
