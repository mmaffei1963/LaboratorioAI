using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ProgrammaAttivitaPerSede : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatiClienti",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "ImpostazioniServizioCliente",
                schema: "clienti");

            migrationBuilder.DropIndex(
                name: "IX_AttivitaProgramma_IdClienteArcLab_Macrocategoria_Anno",
                schema: "clienti",
                table: "AttivitaProgramma");

            migrationBuilder.AlterColumn<int>(
                name: "IdInsediamento",
                schema: "clienti",
                table: "AttivitaProgramma",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "DatiSedi",
                schema: "clienti",
                columns: table => new
                {
                    IdDatiSede = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: false),
                    NumeroLavoratori = table.Column<int>(type: "int", nullable: true),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatiSedi", x => x.IdDatiSede);
                });

            migrationBuilder.CreateTable(
                name: "ImpostazioniServizioSede",
                schema: "clienti",
                columns: table => new
                {
                    IdImpostazioniServizioSede = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    IdInsediamento = table.Column<int>(type: "int", nullable: false),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CodiceConsulenteRiferimento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SopralluoghiAnno = table.Column<byte>(type: "tinyint", nullable: true),
                    RiunioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    ProvaEvacuazioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImpostazioniServizioSede", x => x.IdImpostazioniServizioSede);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttivitaProgramma_IdClienteArcLab_IdInsediamento_Macrocategoria_Anno",
                schema: "clienti",
                table: "AttivitaProgramma",
                columns: new[] { "IdClienteArcLab", "IdInsediamento", "Macrocategoria", "Anno" });

            migrationBuilder.CreateIndex(
                name: "IX_DatiSedi_IdClienteArcLab_IdInsediamento",
                schema: "clienti",
                table: "DatiSedi",
                columns: new[] { "IdClienteArcLab", "IdInsediamento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImpostazioniServizioSede_IdClienteArcLab_IdInsediamento_Macrocategoria",
                schema: "clienti",
                table: "ImpostazioniServizioSede",
                columns: new[] { "IdClienteArcLab", "IdInsediamento", "Macrocategoria" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatiSedi",
                schema: "clienti");

            migrationBuilder.DropTable(
                name: "ImpostazioniServizioSede",
                schema: "clienti");

            migrationBuilder.DropIndex(
                name: "IX_AttivitaProgramma_IdClienteArcLab_IdInsediamento_Macrocategoria_Anno",
                schema: "clienti",
                table: "AttivitaProgramma");

            migrationBuilder.AlterColumn<int>(
                name: "IdInsediamento",
                schema: "clienti",
                table: "AttivitaProgramma",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 0);

            migrationBuilder.CreateTable(
                name: "DatiClienti",
                schema: "clienti",
                columns: table => new
                {
                    IdDatiCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NumeroLavoratori = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatiClienti", x => x.IdDatiCliente);
                });

            migrationBuilder.CreateTable(
                name: "ImpostazioniServizioCliente",
                schema: "clienti",
                columns: table => new
                {
                    IdImpostazioniServizioCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataUltimaModifica = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: false),
                    Macrocategoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NomeUtenteModifica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ProvaEvacuazioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    RiunioneInContratto = table.Column<bool>(type: "bit", nullable: false),
                    SopralluoghiAnno = table.Column<byte>(type: "tinyint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImpostazioniServizioCliente", x => x.IdImpostazioniServizioCliente);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttivitaProgramma_IdClienteArcLab_Macrocategoria_Anno",
                schema: "clienti",
                table: "AttivitaProgramma",
                columns: new[] { "IdClienteArcLab", "Macrocategoria", "Anno" });

            migrationBuilder.CreateIndex(
                name: "IX_DatiClienti_IdClienteArcLab",
                schema: "clienti",
                table: "DatiClienti",
                column: "IdClienteArcLab",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImpostazioniServizioCliente_IdClienteArcLab_Macrocategoria",
                schema: "clienti",
                table: "ImpostazioniServizioCliente",
                columns: new[] { "IdClienteArcLab", "Macrocategoria" },
                unique: true);
        }
    }
}
