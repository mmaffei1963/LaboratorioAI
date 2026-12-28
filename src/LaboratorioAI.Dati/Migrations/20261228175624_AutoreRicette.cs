using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class AutoreRicette : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ricette_IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette",
                column: "IdUtenteCreazione");

            migrationBuilder.CreateIndex(
                name: "IX_Ricette_IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette",
                column: "IdUtenteUltimaModifica");

            migrationBuilder.AddForeignKey(
                name: "FK_Ricette_Utenti_IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette",
                column: "IdUtenteCreazione",
                principalSchema: "sec",
                principalTable: "Utenti",
                principalColumn: "IdUtente",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ricette_Utenti_IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette",
                column: "IdUtenteUltimaModifica",
                principalSchema: "sec",
                principalTable: "Utenti",
                principalColumn: "IdUtente",
                onDelete: ReferentialAction.Restrict);

            // 28/12/2026: recupero dell'autore delle ricette esistenti dal registro attività (log.Audit, «ricetta.salvata»).
            // Solo dati certi, niente autori inventati:
            //  - autore = utente del PRIMO salvataggio registrato, solo se avvenuto entro 2 minuti dalla creazione della ricetta;
            //  - ultima modifica = utente dell'ULTIMO salvataggio registrato, solo se entro 2 minuti dall'ultima modifica.
            // Le altre ricette restano vuote = «non indicato». Date tutte in UTC.
            migrationBuilder.Sql(@"
UPDATE r SET r.IdUtenteCreazione = p.IdUtente
FROM nutri.Ricette r
CROSS APPLY (SELECT TOP 1 a.IdUtente, a.DataOra FROM log.Audit a
             WHERE a.Azione = N'ricetta.salvata' AND a.TipoEntita = N'Ricetta'
               AND a.IdEntita = CAST(r.IdRicetta AS nvarchar(50)) AND a.IdUtente IS NOT NULL
             ORDER BY a.DataOra ASC, a.IdVoce ASC) p
WHERE r.IdUtenteCreazione IS NULL
  AND ABS(DATEDIFF(SECOND, r.DataCreazione, p.DataOra)) <= 120
  AND EXISTS (SELECT 1 FROM sec.Utenti u WHERE u.IdUtente = p.IdUtente);

UPDATE r SET r.IdUtenteUltimaModifica = p.IdUtente
FROM nutri.Ricette r
CROSS APPLY (SELECT TOP 1 a.IdUtente, a.DataOra FROM log.Audit a
             WHERE a.Azione = N'ricetta.salvata' AND a.TipoEntita = N'Ricetta'
               AND a.IdEntita = CAST(r.IdRicetta AS nvarchar(50)) AND a.IdUtente IS NOT NULL
             ORDER BY a.DataOra DESC, a.IdVoce DESC) p
WHERE r.IdUtenteUltimaModifica IS NULL
  AND ABS(DATEDIFF(SECOND, r.DataUltimaModifica, p.DataOra)) <= 120
  AND EXISTS (SELECT 1 FROM sec.Utenti u WHERE u.IdUtente = p.IdUtente);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ricette_Utenti_IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette");

            migrationBuilder.DropForeignKey(
                name: "FK_Ricette_Utenti_IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette");

            migrationBuilder.DropIndex(
                name: "IX_Ricette_IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette");

            migrationBuilder.DropIndex(
                name: "IX_Ricette_IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette");

            migrationBuilder.DropColumn(
                name: "IdUtenteCreazione",
                schema: "nutri",
                table: "Ricette");

            migrationBuilder.DropColumn(
                name: "IdUtenteUltimaModifica",
                schema: "nutri",
                table: "Ricette");
        }
    }
}
