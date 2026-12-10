using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class MetodiNuoviNelleProposte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "IdMetodoArcLab",
                schema: "controlli",
                table: "RigheMetodo",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "AccreditatoLab",
                schema: "controlli",
                table: "RigheMetodo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Attiva",
                schema: "controlli",
                table: "RigheMetodo",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "IdRevisioneAccredia",
                schema: "controlli",
                table: "RigheMetodo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Matrice",
                schema: "controlli",
                table: "RigheMetodo",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MetodoNuovo",
                schema: "controlli",
                table: "RigheMetodo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NoteMetodoNuovo",
                schema: "controlli",
                table: "RigheMetodo",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Parametro",
                schema: "controlli",
                table: "RigheMetodo",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TestoRigaAccredia",
                schema: "controlli",
                table: "RigheMetodo",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataVersioneApprovata",
                schema: "controlli",
                table: "Proposte",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccreditatoLab",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "Attiva",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "IdRevisioneAccredia",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "Matrice",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "MetodoNuovo",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "NoteMetodoNuovo",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "Parametro",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "TestoRigaAccredia",
                schema: "controlli",
                table: "RigheMetodo");

            migrationBuilder.DropColumn(
                name: "DataVersioneApprovata",
                schema: "controlli",
                table: "Proposte");

            migrationBuilder.AlterColumn<int>(
                name: "IdMetodoArcLab",
                schema: "controlli",
                table: "RigheMetodo",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
