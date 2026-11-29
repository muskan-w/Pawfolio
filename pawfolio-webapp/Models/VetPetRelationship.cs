namespace pawfolio_webapp.Models
{
    public enum Status
    {
        Active,
        Revoked
    }
    public enum RelationshipType
    {
        GeneralVet,
        PrimaryVet,
        SpecialistVet,
        EmergencyVet
    }
    public enum AccessLevel
    {
        ReadOnly,
        FullAccess
    }
    public class VetPetRelationship
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public string VetId { get; set; } = string.Empty;

        public Status Status { get; set; } = Status.Active;

        public DateTime RelationshipSince { get; set; } = DateTime.UtcNow;

        public RelationshipType RelationshipType { get; set; } = RelationshipType.GeneralVet;

        public AccessLevel AccessLevel { get; set; } = AccessLevel.ReadOnly;

        public Pet Pet { get; set; } = null!;

        public User Vet { get; set; } = null!;
    }
}
