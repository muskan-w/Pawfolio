using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pawfolio_webapp.Data.Migrations
{
    /// <inheritdoc />
    public partial class Added_VetInfo_Allergy_Symptom_PreviousIllnesses_FoodAmountFrequencyCardsToPetModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Allergies",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClinicContactNumber",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FeedFrequency",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FixedStatus",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FoodAmount",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousIllnesses",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimaryVet",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SymptomTracker",
                table: "Pets",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Allergies",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ClinicContactNumber",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "FeedFrequency",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "FixedStatus",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "FoodAmount",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "PreviousIllnesses",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "PrimaryVet",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "SymptomTracker",
                table: "Pets");
        }
    }
}
