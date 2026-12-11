using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartStylist.Modules.Picks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SentPickVariant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "variant_key",
                schema: "picks",
                table: "sent_picks",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "variant_key",
                schema: "picks",
                table: "sent_picks");
        }
    }
}
