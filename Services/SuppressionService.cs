using ForumApp.Data;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Services;

/// <summary>
/// Centralise les suppressions (messages, forums, thèmes).
/// Les messages se référencent entre eux (sujet/réponses, message parent) :
/// il faut donc supprimer dans le bon ordre, dans une transaction.
/// </summary>
public class SuppressionService
{
    private readonly ApplicationDbContext _db;

    public SuppressionService(ApplicationDbContext db) => _db = db;

    /// <summary>Supprime un message. Si c'est un sujet, toutes ses réponses sont supprimées aussi.</summary>
    public async Task SupprimerPostAsync(int postId)
    {
        var post = await _db.Posts.FindAsync(postId);
        if (post == null) return;

        var ids = new List<int> { post.Id };
        if (post.EstSujet)
            ids.AddRange(await _db.Posts.Where(p => p.FilId == post.Id).Select(p => p.Id).ToListAsync());

        await using var transaction = await _db.Database.BeginTransactionAsync();
        await SupprimerPostsParIdsAsync(ids);
        await transaction.CommitAsync();
    }

    public async Task SupprimerForumAsync(int forumId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await SupprimerContenuForumsAsync(_db.Forums.Where(f => f.Id == forumId).Select(f => f.Id));
        await _db.Forums.Where(f => f.Id == forumId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    public async Task SupprimerThemeAsync(int themeId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await SupprimerContenuForumsAsync(_db.Forums.Where(f => f.ThemeId == themeId).Select(f => f.Id));
        await _db.Forums.Where(f => f.ThemeId == themeId).ExecuteDeleteAsync();
        await _db.Themes.Where(t => t.Id == themeId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    private async Task SupprimerContenuForumsAsync(IQueryable<int> forumIds)
    {
        var ids = await _db.Posts.Where(p => forumIds.Contains(p.ForumId)).Select(p => p.Id).ToListAsync();
        await SupprimerPostsParIdsAsync(ids);
    }

    private async Task SupprimerPostsParIdsAsync(List<int> ids)
    {
        if (ids.Count == 0) return;

        // 1. Détacher les messages qui citent l'un des messages supprimés
        await _db.Posts
            .Where(p => p.ParentId != null && ids.Contains(p.ParentId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ParentId, (int?)null));

        // 2. Supprimer d'abord les réponses, puis les sujets
        //    (les lignes de SuiviMessage et Abonnement disparaissent par cascade)
        await _db.Posts.Where(p => ids.Contains(p.Id) && p.FilId != null).ExecuteDeleteAsync();
        await _db.Posts.Where(p => ids.Contains(p.Id)).ExecuteDeleteAsync();
    }
}
