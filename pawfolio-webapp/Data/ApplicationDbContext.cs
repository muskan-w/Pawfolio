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
        public DbSet<PetCareHistory> PetCareHistory => Set<PetCareHistory>();
        public DbSet<PetComment> PetComments => Set<PetComment>();
        public DbSet<VeterinaryInvite> VeterinaryInvites => Set<VeterinaryInvite>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<VetInfo>()
                .HasOne(vetInfo => vetInfo.User)
                .WithOne(user => user.VetInfo)
                .HasForeignKey<VetInfo>(vetInfo => vetInfo.UserId)
                .OnDelete(DeleteBehavior.Cascade);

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

            modelBuilder.Entity<PetCareHistory>()
                .HasIndex(history => new
                {
                    history.PetId,
                    history.Category,
                    history.EnteredAtUtc
                });

            modelBuilder.Entity<PetComment>()
                .HasOne(comment => comment.Pet)
                .WithMany(pet => pet.Comments)
                .HasForeignKey(comment => comment.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PetComment>()
                .HasOne(comment => comment.Author)
                .WithMany(user => user.PetComments)
                .HasForeignKey(comment => comment.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PetComment>()
                .HasIndex(comment => new { comment.PetId, comment.CreatedAtUtc });

            modelBuilder.Entity<VeterinaryInvite>()
                .HasOne(invite => invite.Pet)
                .WithMany(pet => pet.VeterinaryInvites)
                .HasForeignKey(invite => invite.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<VeterinaryInvite>()
                .HasOne(invite => invite.InvitedByUser)
                .WithMany(user => user.VeterinaryInvites)
                .HasForeignKey(invite => invite.InvitedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VeterinaryInvite>()
                .HasIndex(invite => invite.Token)
                .IsUnique();
        }
    }
}
