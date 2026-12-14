using System.ComponentModel.DataAnnotations;

namespace ForumApp.Models;

/// <summary>Forum : appartient à un thème et contient zéro ou plusieurs messages.</summary>
public class Forum
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Titre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public DateTime DateCreation { get; set; } = DateTime.Now;

    public int ThemeId { get; set; }
    public Theme Theme { get; set; } = null!;

    public ICollection<Post> Posts { get; set; } = new List<Post>();
}
