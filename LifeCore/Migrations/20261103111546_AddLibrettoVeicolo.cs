using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddLibrettoVeicolo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Cilindrata",
                table: "Veicoli",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClasseAmbientale",
                table: "Veicoli",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Colore",
                table: "Veicoli",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Pneumatici",
                table: "Veicoli",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Posti",
                table: "Veicoli",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PotenzaKw",
                table: "Veicoli",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telaio",
                table: "Veicoli",
                type: "nvarchar(17)",
                maxLength: 17,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cilindrata",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "ClasseAmbientale",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "Colore",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "Pneumatici",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "Posti",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "PotenzaKw",
                table: "Veicoli");

            migrationBuilder.DropColumn(
                name: "Telaio",
                table: "Veicoli");
        }
    }
}
