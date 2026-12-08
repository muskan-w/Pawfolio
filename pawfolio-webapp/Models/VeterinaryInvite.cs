using System.ComponentModel.DataAnnotations;

namespace pawfolio_webapp.Models;

public class VeterinaryInvite
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public Pet Pet { get; set; } = null!;

    [Required]
    public string InvitedByUserId { get; set; } = string.Empty;

    public User InvitedByUser { get; set; } = null!;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Token { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }
}
