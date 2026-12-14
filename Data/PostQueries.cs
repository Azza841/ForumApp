using ForumApp.Models;
using ForumApp.ViewModels;

namespace ForumApp.Data;

public static class PostQueries
{
    /// <summary>
    /// Transforme une requête de SUJETS en liste de résumés de discussions
    /// (titre, auteur, nombre de réponses, date du dernier message).
    /// La traduction en SQL est faite par Entity Framework.
    /// </summary>
    public static IQueryable<DiscussionResume> VersResumes(this IQueryable<Post> sujets)
    {
        return sujets.Select(p => new DiscussionResume
        {
            Id = p.Id,
            Titre = p.Titre ?? "",
            Auteur = p.Auteur.UserName ?? "?",
            ForumId = p.ForumId,
            ForumTitre = p.Forum.Titre,
            DateCreation = p.DateCreation,
            NbReponses = p.Reponses.Count(),
            DateDernierMessage = p.Reponses.Max(r => (DateTime?)r.DateCreation) ?? p.DateCreation
        });
    }
}
