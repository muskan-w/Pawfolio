using System.ComponentModel.DataAnnotations;

namespace pawfolio_webapp.Models
{
    public class PetWeightHistory
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        [Range(0.001, double.MaxValue)]
        public double Weight { get; set; }

        [Required]
        [MaxLength(10)]
        public string WeightUnit { get; set; } = string.Empty;

        public DateTime EnteredAtUtc { get; set; }
    }
}
