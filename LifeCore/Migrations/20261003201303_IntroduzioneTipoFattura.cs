using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class IntroduzioneTipoFattura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FatturaLuce");

            migrationBuilder.CreateTable(
                name: "Fatture",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    MeseRiferimento = table.Column<string>(type: "char(7)", unicode: false, fixedLength: true, maxLength: 7, nullable: false),
                    Importo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DataEmissione = table.Column<DateOnly>(type: "date", nullable: false),
                    DataScadenza = table.Column<DateOnly>(type: "date", nullable: false),
                    Pagata = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fatture", x => x.Id);
                    table.CheckConstraint("CK_Fatture_MeseRiferimento", "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/0[1-9]' OR [MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/1[0-2]'");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Fatture_Tipo_MeseRiferimento",
                table: "Fatture",
                columns: new[] { "Tipo", "MeseRiferimento" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Fatture");

            migrationBuilder.CreateTable(
                name: "FatturaLuce",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataEmissione = table.Column<DateOnly>(type: "date", nullable: false),
                    DataScadenza = table.Column<DateOnly>(type: "date", nullable: false),
                    Importo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MeseRiferimento = table.Column<string>(type: "char(7)", unicode: false, fixedLength: true, maxLength: 7, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Pagata = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FatturaLuce", x => x.Id);
                    table.CheckConstraint("CK_FattureLuce_MeseRiferimento", "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/0[1-9]' OR [MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/1[0-2]'");
                });

            migrationBuilder.CreateIndex(
                name: "IX_FatturaLuce_MeseRiferimento",
                table: "FatturaLuce",
                column: "MeseRiferimento",
                unique: true);
        }
    }
}
