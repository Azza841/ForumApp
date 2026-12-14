using System.Security.Claims;
using ForumApp.Data;
using ForumApp.Models;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Controllers;

/// <summary>Messages non lus et archives de l'utilisateur connecté.</summary>
[Authorize]
public class MessagesController : Controller
{
    private readonly ApplicationDbContext _db;

    public MessagesController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Messages écrits par d'autres et pas encore marqués comme lus.</summary>
    private IQueryable<Post> RequeteNonLus(string uid, bool abonnementsSeulement)
    {
        var requete = _db.Posts.Where(p => p.AuteurId != uid &&
                                           !p.Suivis.Any(s => s.UtilisateurId == uid && s.Lu));

        if (abonnementsSeulement)
        {
            // FilId vaut null pour un sujet : dans ce cas la discussion est le message lui-même
            requete = requete.Where(p => _db.Abonnements.Any(a =>
                a.UtilisateurId == uid && a.SujetId == (p.FilId ?? p.Id)));
        }
        return requete;
    }

    [HttpGet]
    public async Task<IActionResult> NonLus(bool abonnementsSeulement = false)
    {
        var uid = UserId;
        var messages = await RequeteNonLus(uid, abonnementsSeulement)
            .OrderByDescending(p => p.DateCreation)
            .Take(200)
            .Select(p => new MessageListeVm
            {
                Id = p.Id,
                SujetId = p.FilId ?? p.Id,
                TitreSujet = p.EstSujet ? (p.Titre ?? "") : (p.Sujet!.Titre ?? ""),
                Auteur = p.Auteur.UserName ?? "?",
                Extrait = p.Message,
                Date = p.DateCreation,
                EstReponse = !p.EstSujet
            })
            .ToListAsync();

        return View(new MessagesVm { Messages = messages, AbonnementsSeulement = abonnementsSeulement });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarquerLu(int id, bool abonnementsSeulement = false)
    {
        if (!await _db.Posts.AnyAsync(p => p.Id == id)) return NotFound();
        await MarquerCommeLusAsync(new List<int> { id }, UserId);
        return RedirectToAction(nameof(NonLus), new { abonnementsSeulement });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarquerToutLu(bool abonnementsSeulement = false)
    {
        var uid = UserId;
        var ids = await RequeteNonLus(uid, abonnementsSeulement).Select(p => p.Id).ToListAsync();
        await MarquerCommeLusAsync(ids, uid);

        TempData["Succes"] = "Tous les messages ont été marqués comme lus et archivés.";
        return RedirectToAction(nameof(NonLus), new { abonnementsSeulement });
    }

    [HttpGet]
    public async Task<IActionResult> Archives()
    {
        var uid = UserId;
        var messages = await _db.SuivisMessages
            .Where(s => s.UtilisateurId == uid && s.Archive)
            .OrderByDescending(s => s.Post.DateCreation)
            .Take(200)
            .Select(s => new MessageListeVm
            {
                Id = s.PostId,
                SujetId = s.Post.FilId ?? s.Post.Id,
                TitreSujet = s.Post.EstSujet ? (s.Post.Titre ?? "") : (s.Post.Sujet!.Titre ?? ""),
                Auteur = s.Post.Auteur.UserName ?? "?",
                Extrait = s.Post.Message,
                Date = s.Post.DateCreation,
                EstReponse = !s.Post.EstSujet
            })
            .ToListAsync();

        return View(new MessagesVm { Messages = messages });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemettreNonLu(int id)
    {
        var uid = UserId;
        await _db.SuivisMessages.Where(s => s.PostId == id && s.UtilisateurId == uid).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Archives));
    }

    /// <summary>Marque lus (et archive) les messages indiqués pour l'utilisateur.</summary>
    private async Task MarquerCommeLusAsync(List<int> ids, string uid)
    {
        if (ids.Count == 0) return;

        var existants = await _db.SuivisMessages
            .Where(s => s.UtilisateurId == uid && ids.Contains(s.PostId))
            .ToListAsync();

        foreach (var suivi in existants)
        {
            suivi.Lu = true;
            suivi.Archive = true;
        }

        var dejaSuivis = existants.Select(s => s.PostId).ToHashSet();
        foreach (var postId in ids.Where(i => !dejaSuivis.Contains(i)))
        {
            _db.SuivisMessages.Add(new SuiviMessage { PostId = postId, UtilisateurId = uid, Lu = true, Archive = true });
        }

        await _db.SaveChangesAsync();
    }
}
