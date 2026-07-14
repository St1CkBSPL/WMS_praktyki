using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemWMS.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Czesci",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nazwa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Sku = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IloscNaStanie = table.Column<int>(type: "int", nullable: true),
                    MinLevel = table.Column<int>(type: "int", nullable: true),
                    Kategoria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LokalizacjaMagazyn = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Czesci", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Czesci");
        }
    }
}
