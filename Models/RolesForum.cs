namespace ForumApp.Models;

/// <summary>Noms des rôles de l'application (constantes utilisables dans [Authorize]).</summary>
public static class RolesForum
{
    /// <summary>Super-utilisateur : valide les inscriptions, gère thèmes/forums et tous les messages.</summary>
    public const string Moderateur = "Moderateur";
}
