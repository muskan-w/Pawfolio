using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pawfolio_webapp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodAndAllergiesToPetCareHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FoodType",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FoodType",
                table: "PetCareHistory",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FoodType",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "FoodType",
                table: "PetCareHistory");
        }
    }
}
