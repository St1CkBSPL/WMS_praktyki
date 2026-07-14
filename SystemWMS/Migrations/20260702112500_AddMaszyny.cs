using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemWMS.Migrations
{
    /// <inheritdoc />
    public partial class AddMaszyny : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Maszyny",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nazwa = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Linia = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Priorytet = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CzyWlaczona = table.Column<bool>(type: "bit", nullable: false),
                    LozyskoBiezace = table.Column<int>(type: "int", nullable: false),
                    LozyskoMax = table.Column<int>(type: "int", nullable: false),
                    SilnikBiezace = table.Column<int>(type: "int", nullable: false),
                    SilnikMax = table.Column<int>(type: "int", nullable: false),
                    Notatka = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Zdjecie = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    ZdjecieContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UtworzonoUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ZaktualizowanoUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Maszyny", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Maszyny");
        }
    }
}

