using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemWMS.Migrations
{
    /// <inheritdoc />
    public partial class AddRuchyMagazynowe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RuchyMagazynowe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CzescId = table.Column<int>(type: "int", nullable: false),
                    NazwaCzesci = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TypRuchu = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ilosc = table.Column<int>(type: "int", nullable: false),
                    IloscPrzed = table.Column<int>(type: "int", nullable: false),
                    IloscPo = table.Column<int>(type: "int", nullable: false),
                    DataUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Uwagi = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuchyMagazynowe", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RuchyMagazynowe_CzescId",
                table: "RuchyMagazynowe",
                column: "CzescId");

            migrationBuilder.CreateIndex(
                name: "IX_RuchyMagazynowe_DataUtc",
                table: "RuchyMagazynowe",
                column: "DataUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RuchyMagazynowe");
        }
    }
}
