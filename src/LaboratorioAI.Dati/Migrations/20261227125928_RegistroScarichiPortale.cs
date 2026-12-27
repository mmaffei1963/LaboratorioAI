using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class RegistroScarichiPortale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScarichiDocumenti",
                schema: "portale",
                columns: table => new
                {
                    IdScarico = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataOraUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Riferimento = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdClienteArcLab = table.Column<int>(type: "int", nullable: true),
                    CodiceSessione = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Operatore = table.Column<bool>(type: "bit", nullable: false),
                    EmailOperatore = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IndirizzoIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NomeFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    Dimensione = table.Column<long>(type: "bigint", nullable: true),
                    ImprontaSha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: true),
                    Esito = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScarichiDocumenti", x => x.IdScarico);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScarichiDocumenti_IdClienteArcLab_DataOraUtc",
                schema: "portale",
                table: "ScarichiDocumenti",
                columns: new[] { "IdClienteArcLab", "DataOraUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ScarichiDocumenti_Tipo_Riferimento",
                schema: "portale",
                table: "ScarichiDocumenti",
                columns: new[] { "Tipo", "Riferimento" });

            // 27/12/2026: registro degli scarichi a sola aggiunta (prova di consegna), come contratti.EventiApprovazione:
            // il trigger rifiuta modifiche e cancellazioni, anche fatte a mano o da un altro programma.
            migrationBuilder.Sql(@"
CREATE TRIGGER [portale].[TR_ScarichiDocumenti_SolaAggiunta]
ON [portale].[ScarichiDocumenti]
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51000, N'Il registro degli scarichi del portale e'' a sola aggiunta: modifiche e cancellazioni non sono ammesse.', 1;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [portale].[TR_ScarichiDocumenti_SolaAggiunta];");

            migrationBuilder.DropTable(
                name: "ScarichiDocumenti",
                schema: "portale");
        }
    }
}
