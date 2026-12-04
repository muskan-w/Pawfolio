using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace pawfolio_webapp.Models
{
    public enum Status
    {
        Active,
        Revoked
    }
    public enum RelationshipType
    {
        [Display(Name = "General Vet")]
        GeneralVet,
        [Display(Name = "Primary Vet")]
        PrimaryVet,
        [Display(Name = "Specialist Vet")]
        SpecialistVet,
        [Display(Name = "Emergency Vet")]
        EmergencyVet
    }
    public enum AccessLevel
    {
        [Display(Name = "Read Only")]
        ReadOnly,
        [Display(Name = "Full Access")]
        FullAccess
    }
    public class VetPetRelationship
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        [Required(ErrorMessage = "Select a veterinary professional.")]
        public string VetId { get; set; } = string.Empty;

        public Status Status { get; set; } = Status.Active;

        public DateTime RelationshipSince { get; set; } = DateTime.UtcNow;

        public RelationshipType RelationshipType { get; set; } = RelationshipType.GeneralVet;

        public AccessLevel AccessLevel { get; set; } = AccessLevel.ReadOnly;

        [ValidateNever]
        public Pet Pet { get; set; } = null!;

        [ValidateNever]
        public User Vet { get; set; } = null!;
    }

    public class VeterinaryOption
    {
        public string Id { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string ClinicName { get; set; } = string.Empty;
    }
}
