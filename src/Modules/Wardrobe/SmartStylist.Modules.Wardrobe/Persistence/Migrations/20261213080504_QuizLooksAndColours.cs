using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartStylist.Modules.Wardrobe.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuizLooksAndColours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "colours",
                schema: "wardrobe",
                table: "style_profiles",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'"); // existing profiles start with none

            migrationBuilder.AddColumn<List<string>>(
                name: "liked_looks",
                schema: "wardrobe",
                table: "style_profiles",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'"); // existing profiles start with none
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "colours",
                schema: "wardrobe",
                table: "style_profiles");

            migrationBuilder.DropColumn(
                name: "liked_looks",
                schema: "wardrobe",
                table: "style_profiles");
        }
    }
}
