using System.ComponentModel.DataAnnotations;

namespace ForumApp.Models;

/// <summary>Thème (catégorie) : regroupe plusieurs forums.</summary>
public class Theme
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Titre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public ICollection<Forum> Forums { get; set; } = new List<Forum>();
}
