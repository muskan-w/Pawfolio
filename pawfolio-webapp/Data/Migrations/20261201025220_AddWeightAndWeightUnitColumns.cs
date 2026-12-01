using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pawfolio_webapp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWeightAndWeightUnitColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            
            migrationBuilder.AddColumn<double>(
                name: "Weight",
                table: "Pets",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WeightUnit",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Weight",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "WeightUnit",
                table: "Pets");
        }
    }
}
