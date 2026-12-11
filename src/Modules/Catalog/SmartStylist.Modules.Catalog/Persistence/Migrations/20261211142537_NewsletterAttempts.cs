using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartStylist.Modules.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NewsletterAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "attempts",
                schema: "catalog",
                table: "newsletter_emails",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "attempts",
                schema: "catalog",
                table: "newsletter_emails");
        }
    }
}
