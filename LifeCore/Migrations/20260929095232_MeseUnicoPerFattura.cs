using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class MeseUnicoPerFattura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FatturaLuce_MeseRiferimento",
                table: "FatturaLuce");

            migrationBuilder.DropColumn(
                name: "MeseRiferimento",
                table: "FatturaLuce");
        }
    }
}
