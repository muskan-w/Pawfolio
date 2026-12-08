using System.ComponentModel.DataAnnotations;

namespace pawfolio_webapp.Models
{
    public class PetCareHistory
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        [Required]
        public CareCategory Category { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Value { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Unit { get; set; }

        [MaxLength(200)]
        public string? FoodAmount { get; set; }

        [MaxLength(100)]
        public string? FeedFrequency { get; set; }

        [MaxLength(20)]
        public string? FoodType { get; set; }

        public DateTime? StartDateUtc { get; set; }

        [MaxLength(200)]
        public string? Frequency { get; set; }

        public DateTime? DiagnosisDateUtc { get; set; }

        public bool? WasTreated { get; set; }

        [MaxLength(2000)]
        public string? TreatmentMedication { get; set; }

        public DateTime? AdministrationDateUtc { get; set; }

        public DateTime? NextVaccinationDateUtc { get; set; }

        [MaxLength(200)]
        public string? DosageFrequency { get; set; }

        [MaxLength(2000)]
        public string? Reason { get; set; }

        public DateTime EnteredAtUtc { get; set; } = DateTime.UtcNow;
    }

    public enum CareCategory
    {
        Weight,
        Vaccination,
        Medication,
        Allergies,
        Food,
        SymptomTracker,
        PreviousIllnesses
    }
}