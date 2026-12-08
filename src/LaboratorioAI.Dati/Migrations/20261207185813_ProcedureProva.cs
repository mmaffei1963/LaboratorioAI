using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaboratorioAI.Dati.Migrations
{
    /// <inheritdoc />
    public partial class ProcedureProva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcedureProva",
                schema: "qualita",
                columns: table => new
                {
                    IdProceduraProva = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codice = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Parametro = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Matrice = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Norma = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reparto = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Attiva = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazioneUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataUltimaModificaUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcedureProva", x => x.IdProceduraProva);
                });

            migrationBuilder.CreateTable(
                name: "ProcedureProvaMetodiArcLab",
                schema: "qualita",
                columns: table => new
                {
                    IdProceduraProvaMetodoArcLab = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdProceduraProva = table.Column<int>(type: "int", nullable: false),
                    IdMetodoArcLab = table.Column<int>(type: "int", nullable: false),
                    Confermato = table.Column<bool>(type: "bit", nullable: false),
                    ConfermatoDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DataConfermaUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false),
                    DataCreazioneUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcedureProvaMetodiArcLab", x => x.IdProceduraProvaMetodoArcLab);
                    table.ForeignKey(
                        name: "FK_ProcedureProvaMetodiArcLab_ProcedureProva_IdProceduraProva",
                        column: x => x.IdProceduraProva,
                        principalSchema: "qualita",
                        principalTable: "ProcedureProva",
                        principalColumn: "IdProceduraProva",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RevisioniProcedureProva",
                schema: "qualita",
                columns: table => new
                {
                    IdRevisioneProceduraProva = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdProceduraProva = table.Column<int>(type: "int", nullable: false),
                    NumeroRevisione = table.Column<int>(type: "int", nullable: false),
                    DataRevisione = table.Column<DateTime>(type: "date", nullable: true),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    NomeFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    LinkSharePoint = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ImprontaFile = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    FileDocx = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    DataCaricamentoUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CaricataDa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevisioniProcedureProva", x => x.IdRevisioneProceduraProva);
                    table.ForeignKey(
                        name: "FK_RevisioniProcedureProva_ProcedureProva_IdProceduraProva",
                        column: x => x.IdProceduraProva,
                        principalSchema: "qualita",
                        principalTable: "ProcedureProva",
                        principalColumn: "IdProceduraProva",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImmaginiProcedureProva",
                schema: "qualita",
                columns: table => new
                {
                    IdImmagineProceduraProva = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRevisioneProceduraProva = table.Column<int>(type: "int", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    TipoContenuto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Dati = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImmaginiProcedureProva", x => x.IdImmagineProceduraProva);
                    table.ForeignKey(
                        name: "FK_ImmaginiProcedureProva_RevisioniProcedureProva_IdRevisioneProceduraProva",
                        column: x => x.IdRevisioneProceduraProva,
                        principalSchema: "qualita",
                        principalTable: "RevisioniProcedureProva",
                        principalColumn: "IdRevisioneProceduraProva",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SezioniProcedureProva",
                schema: "qualita",
                columns: table => new
                {
                    IdSezioneProceduraProva = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRevisioneProceduraProva = table.Column<int>(type: "int", nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Titolo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Punto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Pagina = table.Column<int>(type: "int", nullable: true),
                    Applicato = table.Column<int>(type: "int", nullable: false),
                    Testo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Html = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rimandi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SezioniProcedureProva", x => x.IdSezioneProceduraProva);
                    table.ForeignKey(
                        name: "FK_SezioniProcedureProva_RevisioniProcedureProva_IdRevisioneProceduraProva",
                        column: x => x.IdRevisioneProceduraProva,
                        principalSchema: "qualita",
                        principalTable: "RevisioniProcedureProva",
                        principalColumn: "IdRevisioneProceduraProva",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImmaginiProcedureProva_IdRevisioneProceduraProva_Numero",
                schema: "qualita",
                table: "ImmaginiProcedureProva",
                columns: new[] { "IdRevisioneProceduraProva", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcedureProva_Codice",
                schema: "qualita",
                table: "ProcedureProva",
                column: "Codice",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcedureProvaMetodiArcLab_IdMetodoArcLab",
                schema: "qualita",
                table: "ProcedureProvaMetodiArcLab",
                column: "IdMetodoArcLab");

            migrationBuilder.CreateIndex(
                name: "IX_ProcedureProvaMetodiArcLab_IdProceduraProva_IdMetodoArcLab",
                schema: "qualita",
                table: "ProcedureProvaMetodiArcLab",
                columns: new[] { "IdProceduraProva", "IdMetodoArcLab" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RevisioniProcedureProva_IdProceduraProva_NumeroRevisione",
                schema: "qualita",
                table: "RevisioniProcedureProva",
                columns: new[] { "IdProceduraProva", "NumeroRevisione" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RevisioniProcedureProva_ImprontaFile",
                schema: "qualita",
                table: "RevisioniProcedureProva",
                column: "ImprontaFile");

            migrationBuilder.CreateIndex(
                name: "IX_RevisioniProcedureProva_Vigente",
                schema: "qualita",
                table: "RevisioniProcedureProva",
                column: "IdProceduraProva",
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_SezioniProcedureProva_IdRevisioneProceduraProva_Ordine",
                schema: "qualita",
                table: "SezioniProcedureProva",
                columns: new[] { "IdRevisioneProceduraProva", "Ordine" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImmaginiProcedureProva",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "ProcedureProvaMetodiArcLab",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "SezioniProcedureProva",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "RevisioniProcedureProva",
                schema: "qualita");

            migrationBuilder.DropTable(
                name: "ProcedureProva",
                schema: "qualita");
        }
    }
}
