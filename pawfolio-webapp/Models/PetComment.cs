using System.ComponentModel.DataAnnotations;

namespace pawfolio_webapp.Models;

public class PetComment
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public Pet Pet { get; set; } = null!;

    [Required]
    public string AuthorId { get; set; } = string.Empty;

    public User Author { get; set; } = null!;

    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}