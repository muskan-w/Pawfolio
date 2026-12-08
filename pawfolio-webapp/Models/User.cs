using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace pawfolio_webapp.Models
{
    public class User : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Role { get; set; } = string.Empty;

        public VetInfo? VetInfo { get; set; }

        public ICollection<VetPetRelationship> VetPetRelationships { get; set; } = new List<VetPetRelationship>();

        public ICollection<PetComment> PetComments { get; set; } = new List<PetComment>();

        public ICollection<VeterinaryInvite> VeterinaryInvites { get; set; } = new List<VeterinaryInvite>();
    }
}
