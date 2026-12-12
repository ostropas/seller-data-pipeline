using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketplaceAnalytics.Migrations.Wb
{
    /// <inheritdoc />
    public partial class AddedSridToWb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "srid",
                table: "wb_orders",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "srid",
                table: "wb_orders");
        }
    }
}
