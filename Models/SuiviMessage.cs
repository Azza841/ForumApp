namespace ForumApp.Models;

/// <summary>Lecture d'un message par un utilisateur. Un message lu est automatiquement archivé.</summary>
public class SuiviMessage
{
    public int PostId { get; set; }
    public Post Post { get; set; } = null!;

    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser Utilisateur { get; set; } = null!;

    public bool Lu { get; set; }
    public bool Archive { get; set; }
}
