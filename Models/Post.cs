namespace ForumApp.Models;

/// <summary>
/// Un message du forum. Deux sortes de messages (distinguées par EstSujet) :
///  - un SUJET (EstSujet = true) : lance une discussion, possède un Titre ;
///  - une RÉPONSE (EstSujet = false) : appartient au fil d'un sujet (FilId).
/// </summary>
public class Post
{
    public int Id { get; set; }

    /// <summary>Titre : renseigné uniquement pour un sujet.</summary>
    public string? Titre { get; set; }

    public string Message { get; set; } = string.Empty;

    /// <summary>Mots-clés séparés par des espaces (utilisés par la recherche).</summary>
    public string? MotsCles { get; set; }

    public DateTime DateCreation { get; set; } = DateTime.Now;
    public DateTime? DateModification { get; set; }

    public bool EstSujet { get; set; }

    public int ForumId { get; set; }
    public Forum Forum { get; set; } = null!;

    public string AuteurId { get; set; } = string.Empty;
    public ApplicationUser Auteur { get; set; } = null!;

    /// <summary>Id du sujet qui ouvre le fil (null si ce message EST le sujet).</summary>
    public int? FilId { get; set; }
    public Post? Sujet { get; set; }
    public ICollection<Post> Reponses { get; set; } = new List<Post>();

    /// <summary>Message précédent auquel on répond précisément (optionnel).</summary>
    public int? ParentId { get; set; }
    public Post? Parent { get; set; }

    public ICollection<SuiviMessage> Suivis { get; set; } = new List<SuiviMessage>();
}
