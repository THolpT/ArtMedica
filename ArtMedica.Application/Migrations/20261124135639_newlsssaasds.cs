using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtMedica.Application.Migrations
{
    /// <inheritdoc />
    public partial class newlsssaasds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Preparation",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Types",
                table: "Services");

            migrationBuilder.AddColumn<string>(
                name: "Content",
                table: "Services",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Content",
                table: "Services");

            migrationBuilder.AddColumn<string>(
                name: "Preparation",
                table: "Services",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Types",
                table: "Services",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");
        }
    }
}
