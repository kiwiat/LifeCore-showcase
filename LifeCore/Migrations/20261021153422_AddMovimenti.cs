using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddMovimenti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categorie",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorie", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Conti",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SaldoIniziale = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conti", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Movimenti",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Importo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descrizione = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    ContoId = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Origine = table.Column<int>(type: "int", nullable: false),
                    FatturaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movimenti", x => x.Id);
                    table.CheckConstraint("CK_Movimenti_Importo", "[Importo] > 0");
                    table.ForeignKey(
                        name: "FK_Movimenti_Categorie_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorie",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimenti_Conti_ContoId",
                        column: x => x.ContoId,
                        principalTable: "Conti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimenti_Fatture_FatturaId",
                        column: x => x.FatturaId,
                        principalTable: "Fatture",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Categorie",
                columns: new[] { "Id", "Nome", "Tipo" },
                values: new object[,]
                {
                    { 1, "Casa", 2 },
                    { 2, "Bollette", 2 },
                    { 3, "Spesa alimentare", 2 },
                    { 4, "Trasporti", 2 },
                    { 5, "Ristoranti", 2 },
                    { 6, "Abbonamenti", 2 },
                    { 7, "Salute", 2 },
                    { 8, "Svago", 2 },
                    { 9, "Shopping", 2 },
                    { 10, "Altro", 2 },
                    { 11, "Stipendio", 1 },
                    { 12, "Rimborsi", 1 },
                    { 13, "Regali", 1 },
                    { 14, "Altro", 1 }
                });

            migrationBuilder.InsertData(
                table: "Conti",
                columns: new[] { "Id", "Nome", "SaldoIniziale" },
                values: new object[] { 1, "Conto principale", 0m });

            migrationBuilder.CreateIndex(
                name: "IX_Categorie_Tipo_Nome",
                table: "Categorie",
                columns: new[] { "Tipo", "Nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_CategoriaId",
                table: "Movimenti",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_ContoId",
                table: "Movimenti",
                column: "ContoId");

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_Data",
                table: "Movimenti",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_FatturaId",
                table: "Movimenti",
                column: "FatturaId",
                unique: true,
                filter: "[FatturaId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Movimenti");

            migrationBuilder.DropTable(
                name: "Categorie");

            migrationBuilder.DropTable(
                name: "Conti");
        }
    }
}
