using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billetterie.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddArtistes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ArtisteId",
                table: "Evenements",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Artistes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Artistes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Evenements_ArtisteId",
                table: "Evenements",
                column: "ArtisteId");

            migrationBuilder.AddForeignKey(
                name: "FK_Evenements_Artistes_ArtisteId",
                table: "Evenements",
                column: "ArtisteId",
                principalTable: "Artistes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Evenements_Artistes_ArtisteId",
                table: "Evenements");

            migrationBuilder.DropTable(
                name: "Artistes");

            migrationBuilder.DropIndex(
                name: "IX_Evenements_ArtisteId",
                table: "Evenements");

            migrationBuilder.DropColumn(
                name: "ArtisteId",
                table: "Evenements");
        }
    }
}
