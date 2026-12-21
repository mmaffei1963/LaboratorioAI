using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class CompensoPartnerHse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EccezioniCompensoPartner",
                schema: "provv",
                columns: table => new
                {
                    IdEccezioneCompensoPartner = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodiceVenditore = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CodiceCliente = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    DataDal = table.Column<DateOnly>(type: "date", nullable: true),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Attiva = table.Column<bool>(type: "bit", nullable: false),
                    CreataDa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    DataCreazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificataDa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DataModifica = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EccezioniCompensoPartner", x => x.IdEccezioneCompensoPartner);
                });

            migrationBuilder.CreateTable(
                name: "PagamentiCompensoPartner",
                schema: "provv",
                columns: table => new
                {
                    IdPagamentoCompensoPartner = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodiceVenditore = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataDal = table.Column<DateOnly>(type: "date", nullable: false),
                    DataAl = table.Column<DateOnly>(type: "date", nullable: false),
                    Base = table.Column<byte>(type: "tinyint", nullable: false),
                    Percentuale = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ImportoBase = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    ImportoCompenso = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    NumeroClienti = table.Column<int>(type: "int", nullable: false),
                    Dettaglio = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Riferimento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RegistratoDa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IdUtente = table.Column<int>(type: "int", nullable: true),
                    DataRegistrazione = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Annullato = table.Column<bool>(type: "bit", nullable: false),
                    MotivoAnnullamento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AnnullatoDa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DataAnnullamento = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagamentiCompensoPartner", x => x.IdPagamentoCompensoPartner);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EccezioniCompensoPartner_CodiceVenditore_CodiceCliente",
                schema: "provv",
                table: "EccezioniCompensoPartner",
                columns: new[] { "CodiceVenditore", "CodiceCliente" },
                unique: true,
                filter: "[Attiva] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PagamentiCompensoPartner_CodiceVenditore_DataDal_DataAl",
                schema: "provv",
                table: "PagamentiCompensoPartner",
                columns: new[] { "CodiceVenditore", "DataDal", "DataAl" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EccezioniCompensoPartner",
                schema: "provv");

            migrationBuilder.DropTable(
                name: "PagamentiCompensoPartner",
                schema: "provv");
        }
    }
}
