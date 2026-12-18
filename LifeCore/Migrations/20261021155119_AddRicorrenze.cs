using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddRicorrenze : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Occorrenza",
                table: "Movimenti",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RicorrenzaId",
                table: "Movimenti",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Ricorrenze",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Descrizione = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Importo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Frequenza = table.Column<int>(type: "int", nullable: false),
                    DataInizio = table.Column<DateOnly>(type: "date", nullable: false),
                    NumeroOccorrenze = table.Column<int>(type: "int", nullable: true),
                    DataFine = table.Column<DateOnly>(type: "date", nullable: true),
                    Automatica = table.Column<bool>(type: "bit", nullable: false),
                    OccorrenzeGenerate = table.Column<int>(type: "int", nullable: false),
                    Attiva = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ricorrenze", x => x.Id);
                    table.CheckConstraint("CK_Ricorrenze_Importo", "[Importo] > 0");
                    table.CheckConstraint("CK_Ricorrenze_NumeroOccorrenze", "[NumeroOccorrenze] IS NULL OR [NumeroOccorrenze] > 0");
                    table.ForeignKey(
                        name: "FK_Ricorrenze_Categorie_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorie",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimentiDaConfermare",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RicorrenzaId = table.Column<int>(type: "int", nullable: false),
                    Occorrenza = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Importo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descrizione = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimentiDaConfermare", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimentiDaConfermare_Categorie_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorie",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimentiDaConfermare_Ricorrenze_RicorrenzaId",
                        column: x => x.RicorrenzaId,
                        principalTable: "Ricorrenze",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_RicorrenzaId_Occorrenza",
                table: "Movimenti",
                columns: new[] { "RicorrenzaId", "Occorrenza" },
                unique: true,
                filter: "[RicorrenzaId] IS NOT NULL AND [Occorrenza] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimentiDaConfermare_CategoriaId",
                table: "MovimentiDaConfermare",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimentiDaConfermare_RicorrenzaId_Occorrenza",
                table: "MovimentiDaConfermare",
                columns: new[] { "RicorrenzaId", "Occorrenza" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ricorrenze_Attiva",
                table: "Ricorrenze",
                column: "Attiva");

            migrationBuilder.CreateIndex(
                name: "IX_Ricorrenze_CategoriaId",
                table: "Ricorrenze",
                column: "CategoriaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Movimenti_Ricorrenze_RicorrenzaId",
                table: "Movimenti",
                column: "RicorrenzaId",
                principalTable: "Ricorrenze",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movimenti_Ricorrenze_RicorrenzaId",
                table: "Movimenti");

            migrationBuilder.DropTable(
                name: "MovimentiDaConfermare");

            migrationBuilder.DropTable(
                name: "Ricorrenze");

            migrationBuilder.DropIndex(
                name: "IX_Movimenti_RicorrenzaId_Occorrenza",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "Occorrenza",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "RicorrenzaId",
                table: "Movimenti");
        }
    }
}
