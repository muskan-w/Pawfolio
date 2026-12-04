using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace pawfolio_webapp.Data.Migrations
{
    public partial class AllowReaddingRevokedVetPetRelationship : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VetPetRelationships_PetId_VetId",
                table: "VetPetRelationships");

            migrationBuilder.CreateIndex(
                name: "IX_VetPetRelationships_PetId_VetId",
                table: "VetPetRelationships",
                columns: new[] { "PetId", "VetId" },
                unique: true,
                filter: "[Status] <> 'Revoked'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VetPetRelationships_PetId_VetId",
                table: "VetPetRelationships");

            migrationBuilder.CreateIndex(
                name: "IX_VetPetRelationships_PetId_VetId",
                table: "VetPetRelationships",
                columns: new[] { "PetId", "VetId" },
                unique: true);
        }
    }
}