using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class CandidatureSchedaDiario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Agenzia",
                table: "Candidature",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClienteFinale",
                table: "Candidature",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Condizioni",
                table: "Candidature",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DaAvvisare",
                table: "Candidature",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DistanzaKm",
                table: "Candidature",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Modalita",
                table: "Candidature",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Priorita",
                table: "Candidature",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RalAnnuncioMax",
                table: "Candidature",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RalAnnuncioMin",
                table: "Candidature",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RalIndicata",
                table: "Candidature",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RalProposta",
                table: "Candidature",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referente",
                table: "Candidature",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sede",
                table: "Candidature",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TestoAnnuncio",
                table: "Candidature",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Tipo",
                table: "Candidature",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DomandeCandidatura",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidaturaId = table.Column<int>(type: "int", nullable: false),
                    Testo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Chiarita = table.Column<bool>(type: "bit", nullable: false),
                    Risposta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DomandeCandidatura", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DomandeCandidatura_Candidature_CandidaturaId",
                        column: x => x.CandidaturaId,
                        principalTable: "Candidature",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EventiCandidatura",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidaturaId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Persona = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Testo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventiCandidatura", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventiCandidatura_Candidature_CandidaturaId",
                        column: x => x.CandidaturaId,
                        principalTable: "Candidature",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegoleCandidature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Testo = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegoleCandidature", x => x.Id);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Candidature_DistanzaKm",
                table: "Candidature",
                sql: "[DistanzaKm] IS NULL OR [DistanzaKm] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Candidature_Priorita",
                table: "Candidature",
                sql: "[Priorita] IS NULL OR [Priorita] BETWEEN 1 AND 5");

            migrationBuilder.CreateIndex(
                name: "IX_DomandeCandidatura_CandidaturaId",
                table: "DomandeCandidatura",
                column: "CandidaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_EventiCandidatura_CandidaturaId_Data",
                table: "EventiCandidatura",
                columns: new[] { "CandidaturaId", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DomandeCandidatura");

            migrationBuilder.DropTable(
                name: "EventiCandidatura");

            migrationBuilder.DropTable(
                name: "RegoleCandidature");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Candidature_DistanzaKm",
                table: "Candidature");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Candidature_Priorita",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Agenzia",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "ClienteFinale",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Condizioni",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "DaAvvisare",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "DistanzaKm",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Modalita",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Priorita",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "RalAnnuncioMax",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "RalAnnuncioMin",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "RalIndicata",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "RalProposta",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Referente",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Sede",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "TestoAnnuncio",
                table: "Candidature");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Candidature");
        }
    }
}
