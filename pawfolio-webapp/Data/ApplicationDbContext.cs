using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using pawfolio_webapp.Models;

namespace pawfolio_webapp.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<User>(options)
    {
        // Allow the application to use the Pet model in the database context
        public DbSet<Models.Pet> Pets { get; set; }
        public DbSet<pawfolio_webapp.Models.FileModel> Files => Set<FileModel>();
        public DbSet<VetInfo> VetInfos => Set<VetInfo>();
        public DbSet<VetPetRelationship> VetPetRelationships => Set<VetPetRelationship>();
        public DbSet<PetWeightHistory> PetWeightHistory => Set<PetWeightHistory>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<VetInfo>()
                .HasOne(vetInfo => vetInfo.User)
                .WithOne(user => user.VetInfo)
                .HasForeignKey<VetInfo>(vetInfo => vetInfo.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PetWeightHistory>()
                .HasOne(weightHistory => weightHistory.Pet)
                .WithMany(pet => pet.WeightHistory)
                .HasForeignKey(weightHistory => weightHistory.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PetWeightHistory>()
                .HasIndex(weightHistory => new { weightHistory.PetId, weightHistory.EnteredAtUtc });

            modelBuilder.Entity<VetPetRelationship>()
                .HasOne(relationship => relationship.Pet)
                .WithMany(pet => pet.VetPetRelationships)
                .HasForeignKey(relationship => relationship.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<VetPetRelationship>()
                .HasOne(relationship => relationship.Vet)
                .WithMany(user => user.VetPetRelationships)
                .HasForeignKey(relationship => relationship.VetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VetPetRelationship>()
                .HasIndex(relationship => new { relationship.PetId, relationship.VetId })
                .IsUnique()
                .HasFilter("[Status] <> 'Revoked'");

            modelBuilder.Entity<VetPetRelationship>()
                .Property(relationship => relationship.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            modelBuilder.Entity<VetPetRelationship>()
                .Property(relationship => relationship.RelationshipType)
                .HasConversion<string>()
                .HasMaxLength(50);

            modelBuilder.Entity<VetPetRelationship>()
                .Property(relationship => relationship.AccessLevel)
                .HasConversion<string>()
                .HasMaxLength(20);
        }
    }
}
