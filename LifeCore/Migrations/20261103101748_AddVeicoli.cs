using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class AddVeicoli : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Veicoli",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Modello = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Targa = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Anno = table.Column<int>(type: "int", nullable: true),
                    Alimentazione = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DataImmatricolazione = table.Column<DateOnly>(type: "date", nullable: true),
                    TagliandoOgniKm = table.Column<int>(type: "int", nullable: true),
                    TagliandoOgniMesi = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Attivo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veicoli", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ControlliVeicolo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeicoloId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Km = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlliVeicolo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ControlliVeicolo_Veicoli_VeicoloId",
                        column: x => x.VeicoloId,
                        principalTable: "Veicoli",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InterventiVeicolo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeicoloId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Km = table.Column<int>(type: "int", nullable: true),
                    Luogo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Descrizione = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Esito = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ValidoFino = table.Column<DateOnly>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterventiVeicolo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterventiVeicolo_Veicoli_VeicoloId",
                        column: x => x.VeicoloId,
                        principalTable: "Veicoli",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LettureKm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeicoloId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Km = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LettureKm", x => x.Id);
                    table.CheckConstraint("CK_LettureKm_Km", "[Km] >= 0");
                    table.ForeignKey(
                        name: "FK_LettureKm_Veicoli_VeicoloId",
                        column: x => x.VeicoloId,
                        principalTable: "Veicoli",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OggettiABordo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeicoloId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Presente = table.Column<bool>(type: "bit", nullable: false),
                    Scadenza = table.Column<DateOnly>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OggettiABordo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OggettiABordo_Veicoli_VeicoloId",
                        column: x => x.VeicoloId,
                        principalTable: "Veicoli",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VociControllo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeicoloId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Ordine = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VociControllo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VociControllo_Veicoli_VeicoloId",
                        column: x => x.VeicoloId,
                        principalTable: "Veicoli",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EsitiControllo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ControlloId = table.Column<int>(type: "int", nullable: false),
                    VoceId = table.Column<int>(type: "int", nullable: false),
                    Esito = table.Column<int>(type: "int", nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EsitiControllo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EsitiControllo_ControlliVeicolo_ControlloId",
                        column: x => x.ControlloId,
                        principalTable: "ControlliVeicolo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EsitiControllo_VociControllo_VoceId",
                        column: x => x.VoceId,
                        principalTable: "VociControllo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categorie",
                columns: new[] { "Id", "Nome", "Tipo" },
                values: new object[] { 17, "Auto", 2 });

            migrationBuilder.CreateIndex(
                name: "IX_ControlliVeicolo_VeicoloId",
                table: "ControlliVeicolo",
                column: "VeicoloId");

            migrationBuilder.CreateIndex(
                name: "IX_EsitiControllo_ControlloId",
                table: "EsitiControllo",
                column: "ControlloId");

            migrationBuilder.CreateIndex(
                name: "IX_EsitiControllo_VoceId",
                table: "EsitiControllo",
                column: "VoceId");

            migrationBuilder.CreateIndex(
                name: "IX_InterventiVeicolo_VeicoloId_Tipo_Data",
                table: "InterventiVeicolo",
                columns: new[] { "VeicoloId", "Tipo", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_LettureKm_VeicoloId_Data",
                table: "LettureKm",
                columns: new[] { "VeicoloId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_OggettiABordo_VeicoloId",
                table: "OggettiABordo",
                column: "VeicoloId");

            migrationBuilder.CreateIndex(
                name: "IX_VociControllo_VeicoloId",
                table: "VociControllo",
                column: "VeicoloId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EsitiControllo");

            migrationBuilder.DropTable(
                name: "InterventiVeicolo");

            migrationBuilder.DropTable(
                name: "LettureKm");

            migrationBuilder.DropTable(
                name: "OggettiABordo");

            migrationBuilder.DropTable(
                name: "ControlliVeicolo");

            migrationBuilder.DropTable(
                name: "VociControllo");

            migrationBuilder.DropTable(
                name: "Veicoli");

            migrationBuilder.DeleteData(
                table: "Categorie",
                keyColumn: "Id",
                keyValue: 17);
        }
    }
}
