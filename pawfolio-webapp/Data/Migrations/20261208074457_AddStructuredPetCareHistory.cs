using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pawfolio_webapp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStructuredPetCareHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AdministrationDateUtc",
                table: "PetCareHistory",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DiagnosisDateUtc",
                table: "PetCareHistory",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DosageFrequency",
                table: "PetCareHistory",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Frequency",
                table: "PetCareHistory",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextVaccinationDateUtc",
                table: "PetCareHistory",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "PetCareHistory",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartDateUtc",
                table: "PetCareHistory",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TreatmentMedication",
                table: "PetCareHistory",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WasTreated",
                table: "PetCareHistory",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdministrationDateUtc",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "DiagnosisDateUtc",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "DosageFrequency",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "Frequency",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "NextVaccinationDateUtc",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "StartDateUtc",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "TreatmentMedication",
                table: "PetCareHistory");

            migrationBuilder.DropColumn(
                name: "WasTreated",
                table: "PetCareHistory");
        }
    }
}
