using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Selora.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ShopBrandingAndPageBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BrandingJson",
                table: "Shops",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BrandingJson",
                table: "Shops");
        }
    }
}
