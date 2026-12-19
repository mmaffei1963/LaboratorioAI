using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class InviiSegnatiAMano : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Annullato",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataRegistrazione",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUtenteAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NomeUtenteAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PerAltraStrada",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Annullato",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "DataAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "DataRegistrazione",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "IdUtenteAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "MotivoAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "NomeUtenteAnnullamento",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");

            migrationBuilder.DropColumn(
                name: "PerAltraStrada",
                schema: "accettazione",
                table: "InviiLaboratoriEsterni");
        }
    }
}
