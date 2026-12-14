namespace ForumApp.Models;

/// <summary>Abonnement d'un utilisateur à une discussion (un sujet).</summary>
public class Abonnement
{
    public int SujetId { get; set; }
    public Post Sujet { get; set; } = null!;

    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser Utilisateur { get; set; } = null!;

    public DateTime DateAbonnement { get; set; } = DateTime.Now;
}
