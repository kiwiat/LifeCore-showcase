using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddProfittiDeposito : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProfittiDeposito",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContoId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Profitto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfittiDeposito", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProfittiDeposito_Conti_ContoId",
                        column: x => x.ContoId,
                        principalTable: "Conti",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProfittiDeposito_ContoId_Data",
                table: "ProfittiDeposito",
                columns: new[] { "ContoId", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProfittiDeposito");
        }
    }
}
