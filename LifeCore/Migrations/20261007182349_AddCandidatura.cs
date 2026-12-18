using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidatura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Candidature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DataCandidatura = table.Column<DateOnly>(type: "date", nullable: false),
                    Azienda = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ruolo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Portale = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Stato = table.Column<int>(type: "int", nullable: false),
                    LinkOfferta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candidature", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Candidature");
        }
    }
}
