using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemWMS.Migrations
{
    public partial class AddWarehouses : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Magazyny",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nazwa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Magazyny", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Magazyny",
                columns: new[] { "Id", "Nazwa" },
                values: new object[,]
                {
                    { 1, "Magazyn A" },
                    { 2, "Magazyn B" },
                    { 3, "Magazyn C" }
                });

            migrationBuilder.AddColumn<int>(
                name: "MagazynId",
                table: "Czesci",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE Czesci
                SET MagazynId = CASE
                    WHEN LokalizacjaMagazyn LIKE 'B%' THEN 2
                    WHEN LokalizacjaMagazyn LIKE 'C%' THEN 3
                    ELSE 1
                END
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Magazyny_Nazwa",
                table: "Magazyny",
                column: "Nazwa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Czesci_MagazynId",
                table: "Czesci",
                column: "MagazynId");

            migrationBuilder.AddForeignKey(
                name: "FK_Czesci_Magazyny_MagazynId",
                table: "Czesci",
                column: "MagazynId",
                principalTable: "Magazyny",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Czesci_Magazyny_MagazynId",
                table: "Czesci");

            migrationBuilder.DropIndex(
                name: "IX_Czesci_MagazynId",
                table: "Czesci");

            migrationBuilder.DropColumn(
                name: "MagazynId",
                table: "Czesci");

            migrationBuilder.DropTable(
                name: "Magazyny");
        }
    }
}
