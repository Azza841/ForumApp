using System.Security.Claims;
using ForumApp.Data;
using ForumApp.Models;
using ForumApp.Services;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Controllers;

/// <summary>Sujets et réponses : lecture publique, écriture réservée aux utilisateurs connectés.</summary>
public class DiscussionsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SuppressionService _suppression;

    public DiscussionsController(ApplicationDbContext db, SuppressionService suppression)
    {
        _db = db;
        _suppression = suppression;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool EstModerateur => User.IsInRole(RolesForum.Moderateur);

    /// <summary>Règle de droits : un utilisateur gère ses propres messages, un modérateur gère tous les messages.</summary>
    private bool PeutGerer(Post p) => UserId != null && (EstModerateur || p.AuteurId == UserId);

    // ---------------- Lire une discussion ----------------
    [HttpGet]
    public async Task<IActionResult> Details(int id, int? repondreA)
    {
        var sujet = await _db.Posts
            .Include(p => p.Auteur)
            .Include(p => p.Forum).ThenInclude(f => f.Theme)
            .FirstOrDefaultAsync(p => p.Id == id && p.EstSujet);
        if (sujet == null) return NotFound();

        var reponses = await _db.Posts
            .Include(p => p.Auteur)
            .Where(p => p.FilId == id)
            .OrderBy(p => p.DateCreation)
            .ToListAsync();

        // Pseudonyme de l'auteur de chaque message (pour afficher « en réponse à ... »)
        var pseudos = reponses.ToDictionary(r => r.Id, r => r.Auteur.UserName ?? "?");
        pseudos[sujet.Id] = sujet.Auteur.UserName ?? "?";

        var vm = new DiscussionDetailsVm
        {
            SujetId = sujet.Id,
            ForumId = sujet.ForumId,
            ForumTitre = sujet.Forum.Titre,
            ThemeTitre = sujet.Forum.Theme.Titre,
            Sujet = VersVm(sujet, pseudos),
            Reponses = reponses.Select(r => VersVm(r, pseudos)).ToList()
        };

        var uid = UserId;
        if (uid != null)
            vm.EstAbonne = await _db.Abonnements.AnyAsync(a => a.SujetId == id && a.UtilisateurId == uid);

        if (repondreA.HasValue && pseudos.TryGetValue(repondreA.Value, out var auteurCite))
        {
            vm.ParentId = repondreA;
            vm.ParentAuteur = auteurCite;
        }

        return View(vm);
    }

    private PostVm VersVm(Post p, Dictionary<int, string> pseudos) => new()
    {
        Id = p.Id,
        EstSujet = p.EstSujet,
        Titre = p.Titre,
        Message = p.Message,
        MotsCles = p.MotsCles,
        DateCreation = p.DateCreation,
        DateModification = p.DateModification,
        AuteurPseudo = p.Auteur.UserName ?? "?",
        AuteurAvatar = p.Auteur.CheminAvatar,
        AuteurSignature = p.Auteur.Signature,
        ParentId = p.ParentId,
        ParentAuteur = p.ParentId.HasValue && pseudos.TryGetValue(p.ParentId.Value, out var nom) ? nom : null,
        PeutGerer = PeutGerer(p)
    };

    // ---------------- Nouveau sujet ----------------
    [Authorize, HttpGet]
    public async Task<IActionResult> Create(int forumId)
    {
        var forum = await _db.Forums.FindAsync(forumId);
        if (forum == null) return NotFound();
        return View(new SujetFormVm { ForumId = forum.Id, ForumTitre = forum.Titre });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SujetFormVm vm)
    {
        var forum = await _db.Forums.FindAsync(vm.ForumId);
        if (forum == null) return NotFound();

        if (!ModelState.IsValid)
        {
            vm.ForumTitre = forum.Titre;
            return View(vm);
        }

        var sujet = new Post
        {
            Titre = vm.Titre.Trim(),
            Message = vm.Message.Trim(),
            MotsCles = string.IsNullOrWhiteSpace(vm.MotsCles) ? null : vm.MotsCles.Trim(),
            EstSujet = true,
            ForumId = forum.Id,
            AuteurId = UserId!   // date de création et signature : automatiques
        };
        _db.Posts.Add(sujet);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = sujet.Id });
    }

    // ---------------- Répondre ----------------
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReponseVm vm)
    {
        var sujet = await _db.Posts.FirstOrDefaultAsync(p => p.Id == vm.SujetId && p.EstSujet);
        if (sujet == null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Erreur"] = "Le message ne peut pas être vide.";
            return RedirectToAction(nameof(Details), new { id = vm.SujetId });
        }

        // Le message cité doit appartenir à la même discussion
        int? parentId = null;
        if (vm.ParentId.HasValue &&
            await _db.Posts.AnyAsync(p => p.Id == vm.ParentId.Value && (p.Id == sujet.Id || p.FilId == sujet.Id)))
        {
            parentId = vm.ParentId;
        }

        var reponse = new Post
        {
            Message = vm.Message.Trim(),
            EstSujet = false,
            ForumId = sujet.ForumId,
            FilId = sujet.Id,
            ParentId = parentId,
            AuteurId = UserId!
        };
        _db.Posts.Add(reponse);
        await _db.SaveChangesAsync();

        return Redirect(Url.Action(nameof(Details), new { id = sujet.Id }) + "#post-" + reponse.Id);
    }

    // ---------------- Modifier ----------------
    [Authorize, HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();
        if (!PeutGerer(post)) return Forbid();

        return View(new ModifierPostVm
        {
            Id = post.Id,
            EstSujet = post.EstSujet,
            Titre = post.Titre,
            Message = post.Message,
            MotsCles = post.MotsCles
        });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ModifierPostVm vm)
    {
        var post = await _db.Posts.FindAsync(vm.Id);
        if (post == null) return NotFound();
        if (!PeutGerer(post)) return Forbid();

        vm.EstSujet = post.EstSujet;
        if (post.EstSujet && string.IsNullOrWhiteSpace(vm.Titre))
            ModelState.AddModelError(nameof(vm.Titre), "Le titre est obligatoire.");

        if (!ModelState.IsValid) return View(vm);

        post.Message = vm.Message.Trim();
        if (post.EstSujet)
        {
            post.Titre = vm.Titre!.Trim();
            post.MotsCles = string.IsNullOrWhiteSpace(vm.MotsCles) ? null : vm.MotsCles.Trim();
        }
        post.DateModification = DateTime.Now;
        await _db.SaveChangesAsync();

        var sujetId = post.EstSujet ? post.Id : post.FilId;
        return Redirect(Url.Action(nameof(Details), new { id = sujetId }) + "#post-" + post.Id);
    }

    // ---------------- Supprimer ----------------
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();
        if (!PeutGerer(post)) return Forbid();

        var estSujet = post.EstSujet;
        var forumId = post.ForumId;
        var filId = post.FilId;

        await _suppression.SupprimerPostAsync(id);

        if (estSujet)
        {
            TempData["Succes"] = "Le sujet et ses réponses ont été supprimés.";
            return RedirectToAction("Details", "Forums", new { id = forumId });
        }

        TempData["Succes"] = "Le message a été supprimé.";
        return RedirectToAction(nameof(Details), new { id = filId });
    }

    // ---------------- Abonnements ----------------
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Subscribe(int id)
    {
        var uid = UserId!;
        if (!await _db.Posts.AnyAsync(p => p.Id == id && p.EstSujet)) return NotFound();

        if (!await _db.Abonnements.AnyAsync(a => a.SujetId == id && a.UtilisateurId == uid))
        {
            _db.Abonnements.Add(new Abonnement { SujetId = id, UtilisateurId = uid });
            await _db.SaveChangesAsync();
        }
        TempData["Succes"] = "Vous êtes abonné à cette discussion.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unsubscribe(int id, string? retour)
    {
        var uid = UserId!;
        await _db.Abonnements.Where(a => a.SujetId == id && a.UtilisateurId == uid).ExecuteDeleteAsync();
        TempData["Succes"] = "Vous êtes désabonné de cette discussion.";

        if (retour == "abonnements") return RedirectToAction(nameof(Abonnements));
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Abonnements()
    {
        var uid = UserId!;
        var discussions = await _db.Abonnements
            .Where(a => a.UtilisateurId == uid)
            .Select(a => a.Sujet)
            .VersResumes()
            .OrderByDescending(d => d.DateDernierMessage)
            .ToListAsync();

        return View(discussions);
    }
}
