using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddRoundUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ApplicaRoundUp",
                table: "Ricorrenze",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ApplicaRoundUp",
                table: "MovimentiDaConfermare",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ApplicaRoundUp",
                table: "Movimenti",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "RoundUp",
                table: "Movimenti",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movimenti_RoundUp",
                table: "Movimenti",
                sql: "[RoundUp] >= 0 AND [RoundUp] <= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Movimenti_RoundUp",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "ApplicaRoundUp",
                table: "Ricorrenze");

            migrationBuilder.DropColumn(
                name: "ApplicaRoundUp",
                table: "MovimentiDaConfermare");

            migrationBuilder.DropColumn(
                name: "ApplicaRoundUp",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "RoundUp",
                table: "Movimenti");
        }
    }
}
