using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddContiDeposito : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ApplicaSaveback",
                table: "Ricorrenze",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ContoDestinazioneId",
                table: "Ricorrenze",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContoId",
                table: "Ricorrenze",
                type: "int",
                nullable: false,
                defaultValue: 1); // le righe esistenti appartengono al conto principale

            migrationBuilder.AddColumn<bool>(
                name: "ApplicaSaveback",
                table: "MovimentiDaConfermare",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ContoDestinazioneId",
                table: "MovimentiDaConfermare",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContoId",
                table: "MovimentiDaConfermare",
                type: "int",
                nullable: false,
                defaultValue: 1); // le righe esistenti appartengono al conto principale

            migrationBuilder.AddColumn<bool>(
                name: "ApplicaSaveback",
                table: "Movimenti",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ContoDestinazioneId",
                table: "Movimenti",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Saveback",
                table: "Movimenti",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DataSaldoIniziale",
                table: "Conti",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Tipo",
                table: "Conti",
                type: "int",
                nullable: false,
                defaultValue: 1); // Liquidita

            migrationBuilder.InsertData(
                table: "Categorie",
                columns: new[] { "Id", "Nome", "Tipo" },
                values: new object[,]
                {
                    { 15, "Investimento", 3 },
                    { 16, "Giroconto", 3 }
                });

            migrationBuilder.UpdateData(
                table: "Conti",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DataSaldoIniziale", "Tipo" },
                values: new object[] { null, 1 });

            migrationBuilder.InsertData(
                table: "Conti",
                columns: new[] { "Id", "DataSaldoIniziale", "Nome", "SaldoIniziale", "Tipo" },
                values: new object[] { 2, null, "Deposito ETF", 0m, 2 });

            migrationBuilder.CreateIndex(
                name: "IX_Ricorrenze_ContoDestinazioneId",
                table: "Ricorrenze",
                column: "ContoDestinazioneId");

            migrationBuilder.CreateIndex(
                name: "IX_Ricorrenze_ContoId",
                table: "Ricorrenze",
                column: "ContoId");

            migrationBuilder.CreateIndex(
                name: "IX_Movimenti_ContoDestinazioneId",
                table: "Movimenti",
                column: "ContoDestinazioneId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movimenti_Saveback",
                table: "Movimenti",
                sql: "[Saveback] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movimenti_Trasferimento",
                table: "Movimenti",
                sql: "([Tipo] = 3 AND [ContoDestinazioneId] IS NOT NULL AND [ContoDestinazioneId] <> [ContoId]) OR ([Tipo] <> 3 AND [ContoDestinazioneId] IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_Movimenti_Conti_ContoDestinazioneId",
                table: "Movimenti",
                column: "ContoDestinazioneId",
                principalTable: "Conti",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ricorrenze_Conti_ContoDestinazioneId",
                table: "Ricorrenze",
                column: "ContoDestinazioneId",
                principalTable: "Conti",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ricorrenze_Conti_ContoId",
                table: "Ricorrenze",
                column: "ContoId",
                principalTable: "Conti",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movimenti_Conti_ContoDestinazioneId",
                table: "Movimenti");

            migrationBuilder.DropForeignKey(
                name: "FK_Ricorrenze_Conti_ContoDestinazioneId",
                table: "Ricorrenze");

            migrationBuilder.DropForeignKey(
                name: "FK_Ricorrenze_Conti_ContoId",
                table: "Ricorrenze");

            migrationBuilder.DropIndex(
                name: "IX_Ricorrenze_ContoDestinazioneId",
                table: "Ricorrenze");

            migrationBuilder.DropIndex(
                name: "IX_Ricorrenze_ContoId",
                table: "Ricorrenze");

            migrationBuilder.DropIndex(
                name: "IX_Movimenti_ContoDestinazioneId",
                table: "Movimenti");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Movimenti_Saveback",
                table: "Movimenti");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Movimenti_Trasferimento",
                table: "Movimenti");

            migrationBuilder.DeleteData(
                table: "Categorie",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Categorie",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Conti",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DropColumn(
                name: "ApplicaSaveback",
                table: "Ricorrenze");

            migrationBuilder.DropColumn(
                name: "ContoDestinazioneId",
                table: "Ricorrenze");

            migrationBuilder.DropColumn(
                name: "ContoId",
                table: "Ricorrenze");

            migrationBuilder.DropColumn(
                name: "ApplicaSaveback",
                table: "MovimentiDaConfermare");

            migrationBuilder.DropColumn(
                name: "ContoDestinazioneId",
                table: "MovimentiDaConfermare");

            migrationBuilder.DropColumn(
                name: "ContoId",
                table: "MovimentiDaConfermare");

            migrationBuilder.DropColumn(
                name: "ApplicaSaveback",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "ContoDestinazioneId",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "Saveback",
                table: "Movimenti");

            migrationBuilder.DropColumn(
                name: "DataSaldoIniziale",
                table: "Conti");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Conti");
        }
    }
}
