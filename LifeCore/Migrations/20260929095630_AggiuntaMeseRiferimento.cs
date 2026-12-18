using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AggiuntaMeseRiferimento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FatturaLuce_MeseRiferimento",
                table: "FatturaLuce");

            migrationBuilder.DropColumn(
                name: "MeseRiferimento",
                table: "FatturaLuce");

            migrationBuilder.AddColumn<int>(
                name: "Anno",
                table: "FatturaLuce",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Mese",
                table: "FatturaLuce",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_FatturaLuce_Anno_Mese",
                table: "FatturaLuce",
                columns: new[] { "Anno", "Mese" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_FattureLuce_Mese",
                table: "FatturaLuce",
                sql: "[Mese] BETWEEN 1 AND 12");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FatturaLuce_Anno_Mese",
                table: "FatturaLuce");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FattureLuce_Mese",
                table: "FatturaLuce");

            migrationBuilder.DropColumn(
                name: "Anno",
                table: "FatturaLuce");

            migrationBuilder.DropColumn(
                name: "Mese",
                table: "FatturaLuce");

            migrationBuilder.AddColumn<DateOnly>(
                name: "MeseRiferimento",
                table: "FatturaLuce",
                type: "date",
                nullable: false,
                computedColumnSql: "DATEFROMPARTS(YEAR([DataEmissione]), MONTH([DataEmissione]), 1)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_FatturaLuce_MeseRiferimento",
                table: "FatturaLuce",
                column: "MeseRiferimento",
                unique: true);
        }
    }
}
