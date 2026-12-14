using Microsoft.AspNetCore.Identity;

namespace ForumApp.Models;

/// <summary>
/// Utilisateur du forum. Hérite de IdentityUser qui fournit déjà :
/// Id, UserName (= le pseudonyme), Email, PasswordHash (mot de passe haché), etc.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Nom du fichier de l'avatar (stocké dans wwwroot/uploads/avatars).</summary>
    public string? CheminAvatar { get; set; }

    public string? Signature { get; set; }

    /// <summary>false tant qu'un modérateur n'a pas validé l'inscription.</summary>
    public bool Valide { get; set; }

    /// <summary>false si un modérateur a désactivé le compte.</summary>
    public bool Actif { get; set; } = true;

    public DateTime DateInscription { get; set; } = DateTime.Now;

    public ICollection<Post> Posts { get; set; } = new List<Post>();
}
