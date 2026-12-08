// Pet creation 

// Import error message/required tag 
using System.ComponentModel.DataAnnotations;

namespace pawfolio_webapp.Models
{
    // Pet in the application with properties/error handling 
    public class Pet
    {
        // ID for each pet 
        public int Id { get; set; }

        // Link the pet specifically to the user who created it
        public string? UserId { get; set; }

        public ICollection<VetPetRelationship> VetPetRelationships { get; set; } = new List<VetPetRelationship>();

        public ICollection<PetWeightHistory> WeightHistory { get; set; } = new List<PetWeightHistory>();

        [Required(ErrorMessage = "Please enter the pet's name.")]
        public string Name { get; set; } 

        [Required(ErrorMessage = "Please enter the pet's breed.")]
        public string Breed { get; set; } 

        [Required(ErrorMessage = "Please enter the pet's age.")]
        [Range(0, 100, ErrorMessage = "Please enter a valid age between 0 and 100.")]
        public int Age { get; set; }

        [Required(ErrorMessage = "Please enter the pet's gender.")]
        public string Gender { get; set; } 

        [Required(ErrorMessage = "Please enter the pet's species.")]
        public string Species { get; set; }

        [Required(ErrorMessage = "Please enter if your pet is fixed or not.")]
        public string? FixedStatus { get; set; }

        public byte[]? ImageData { get; set; }

        public string? ImageContentType { get; set; }

        public double? Weight { get; set; }

        public string? WeightUnit { get; set; }

        public string? Food { get; set; }

        public string? Medication { get; set; }

        public string? Vaccination { get; set; }
        public string? Allergies { get; set; }
        public string? PreviousIllnesses { get; set; }
        public string? SymptomTracker { get; set; }

        public string? FoodAmount { get; set; }
        public string? FeedFrequency { get; set; }
        public string? PrimaryVet { get; set; }
        public string? ClinicContactNumber { get; set; }

        //enmums for weight unit, gender, and species
        public enum WeightUnitSelection
        {
            kg,
            lbs
        }
        public enum GenderSelection
        {
            Female,
            Male
        }
        public enum SpeciesSelection
        {
            Dog,
            Cat,
            Bird,
            Reptile,
            Other
        }

        public enum FixedStatusSelection
        {
            Fixed,
            NotFixed
        }

        // Constructor for the Pet class to initialize properties
        public Pet()
        {
            Name = string.Empty;
            Breed = string.Empty;
            Age = 0;
            Gender = string.Empty;
            Species = string.Empty;
            FixedStatus = string.Empty;
        }
    }
}
