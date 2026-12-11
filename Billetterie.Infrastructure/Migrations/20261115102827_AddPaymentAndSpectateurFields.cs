using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billetterie.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentAndSpectateurFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DomicileAdresse",
                table: "Spectateurs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "DomicileLatitude",
                table: "Spectateurs",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "DomicileLongitude",
                table: "Spectateurs",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeBillet",
                table: "Achats",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DatePaiement",
                table: "Achats",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModePaiement",
                table: "Achats",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "CarteBancaire");

            migrationBuilder.AddColumn<int>(
                name: "PointDeVenteId",
                table: "Achats",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferencePaiement",
                table: "Achats",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReservationExpireLe",
                table: "Achats",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PointsVente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Adresse = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ville = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    Telephone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Horaires = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointsVente", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Achats_CodeBillet",
                table: "Achats",
                column: "CodeBillet",
                unique: true,
                filter: "[CodeBillet] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Achats_PointDeVenteId",
                table: "Achats",
                column: "PointDeVenteId");

            migrationBuilder.AddForeignKey(
                name: "FK_Achats_PointsVente_PointDeVenteId",
                table: "Achats",
                column: "PointDeVenteId",
                principalTable: "PointsVente",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Achats_PointsVente_PointDeVenteId",
                table: "Achats");

            migrationBuilder.DropTable(
                name: "PointsVente");

            migrationBuilder.DropIndex(
                name: "IX_Achats_CodeBillet",
                table: "Achats");

            migrationBuilder.DropIndex(
                name: "IX_Achats_PointDeVenteId",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "DomicileAdresse",
                table: "Spectateurs");

            migrationBuilder.DropColumn(
                name: "DomicileLatitude",
                table: "Spectateurs");

            migrationBuilder.DropColumn(
                name: "DomicileLongitude",
                table: "Spectateurs");

            migrationBuilder.DropColumn(
                name: "CodeBillet",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "DatePaiement",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "ModePaiement",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "PointDeVenteId",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "ReferencePaiement",
                table: "Achats");

            migrationBuilder.DropColumn(
                name: "ReservationExpireLe",
                table: "Achats");
        }
    }
}
