using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using pawfolio_webapp.Data;
using pawfolio_webapp.Models;

namespace pawfolio_webapp.Tests.Models;

[TestClass]
public class VetPetRelationshipTests
{
    [TestMethod]
    public void NewRelationship_UsesExpectedDefaults()
    {
        var relationship = new VetPetRelationship();

        Assert.AreEqual(Status.Active, relationship.Status);
        Assert.AreEqual(RelationshipType.GeneralVet, relationship.RelationshipType);
        Assert.AreEqual(AccessLevel.ReadOnly, relationship.AccessLevel);
        Assert.IsTrue(relationship.RelationshipSince <= DateTime.UtcNow);
    }

    [TestMethod]
    public void EnumProperties_AreConfiguredToStoreNamesAsStrings()
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(typeof(VetPetRelationship));

        Assert.IsNotNull(entityType);

        var statusProperty = entityType.FindProperty(nameof(VetPetRelationship.Status));
        var relationshipTypeProperty = entityType.FindProperty(nameof(VetPetRelationship.RelationshipType));
        var accessLevelProperty = entityType.FindProperty(nameof(VetPetRelationship.AccessLevel));

        Assert.AreEqual("Active", statusProperty!.GetTypeMapping().Converter!.ConvertToProvider(Status.Active));
        Assert.AreEqual("GeneralVet", relationshipTypeProperty!.GetTypeMapping().Converter!.ConvertToProvider(RelationshipType.GeneralVet));
        Assert.AreEqual("FullAccess", accessLevelProperty!.GetTypeMapping().Converter!.ConvertToProvider(AccessLevel.FullAccess));
    }

    [TestMethod]
    public void Relationship_CanBeSavedAndLoaded()
    {
        using var context = CreateContext();
        var relationship = new VetPetRelationship
        {
            PetId = 12,
            VetId = "vet-1",
            Status = Status.Active,
            RelationshipType = RelationshipType.SpecialistVet,
            AccessLevel = AccessLevel.FullAccess
        };

        context.VetPetRelationships.Add(relationship);
        context.SaveChanges();

        var savedRelationship = context.VetPetRelationships.Single();

        Assert.AreEqual(12, savedRelationship.PetId);
        Assert.AreEqual("vet-1", savedRelationship.VetId);
        Assert.AreEqual(Status.Active, savedRelationship.Status);
        Assert.AreEqual(RelationshipType.SpecialistVet, savedRelationship.RelationshipType);
        Assert.AreEqual(AccessLevel.FullAccess, savedRelationship.AccessLevel);
    }

    [TestMethod]
    public void Relationship_HasPetAndVetForeignKeys()
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(typeof(VetPetRelationship));

        Assert.IsNotNull(entityType);

        var foreignKeys = entityType.GetForeignKeys().ToList();

        Assert.IsTrue(foreignKeys.Any(foreignKey =>
            foreignKey.Properties.Single().Name == nameof(VetPetRelationship.PetId) &&
            foreignKey.PrincipalEntityType.ClrType == typeof(Pet)));

        Assert.IsTrue(foreignKeys.Any(foreignKey =>
            foreignKey.Properties.Single().Name == nameof(VetPetRelationship.VetId) &&
            foreignKey.PrincipalEntityType.ClrType == typeof(User)));
    }

    [TestMethod]
    public void Relationship_HasUniquePetAndVetIndex()
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(typeof(VetPetRelationship));

        Assert.IsNotNull(entityType);

        var index = entityType.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(VetPetRelationship.PetId),
                    nameof(VetPetRelationship.VetId)
                }));

        Assert.IsTrue(index.IsUnique);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
