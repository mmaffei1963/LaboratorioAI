using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class PrezziMinimiPreventivi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PrezzoMinimo",
                schema: "preventivi",
                table: "Righe",
                type: "money",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RiferimentoMinimo",
                schema: "preventivi",
                table: "Righe",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SottoMinimo",
                schema: "preventivi",
                table: "Righe",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataRichiestaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUtenteApprovatore",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImprontaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImprontaRichiestaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NomeApprovatore",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RichiedeApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ImprontaApprovazione",
                schema: "preventivi",
                table: "Preventivi",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrezzoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RiferimentoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SottoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrezzoMinimo",
                schema: "preventivi",
                table: "Righe");

            migrationBuilder.DropColumn(
                name: "RiferimentoMinimo",
                schema: "preventivi",
                table: "Righe");

            migrationBuilder.DropColumn(
                name: "SottoMinimo",
                schema: "preventivi",
                table: "Righe");

            migrationBuilder.DropColumn(
                name: "DataApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "DataRichiestaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "IdUtenteApprovatore",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "ImprontaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "ImprontaRichiestaApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "NomeApprovatore",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "RichiedeApprovazione",
                schema: "cons",
                table: "PreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "ImprontaApprovazione",
                schema: "preventivi",
                table: "Preventivi");

            migrationBuilder.DropColumn(
                name: "PrezzoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "RiferimentoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza");

            migrationBuilder.DropColumn(
                name: "SottoMinimo",
                schema: "cons",
                table: "AnalisiPreventiviConsulenza");
        }
    }
}
