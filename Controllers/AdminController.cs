using System.Security.Claims;
using ForumApp.Data;
using ForumApp.Models;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Controllers;

/// <summary>Administration des utilisateurs : réservée aux modérateurs (super-utilisateurs).</summary>
[Authorize(Roles = RolesForum.Moderateur)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    private string MonId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Utilisateurs()
    {
        var utilisateurs = await _userManager.Users
            .OrderBy(u => u.Valide)          // les inscriptions à valider en premier
            .ThenBy(u => u.UserName)
            .ToListAsync();

        var moderateurs = (await _userManager.GetUsersInRoleAsync(RolesForum.Moderateur))
            .Select(u => u.Id).ToHashSet();

        var nbMessages = await _db.Posts
            .GroupBy(p => p.AuteurId)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N);

        var lignes = utilisateurs.Select(u => new UtilisateurLigneVm
        {
            Id = u.Id,
            Pseudonyme = u.UserName ?? "?",
            Email = u.Email ?? "",
            DateInscription = u.DateInscription,
            Valide = u.Valide,
            Actif = u.Actif,
            EstModerateur = moderateurs.Contains(u.Id),
            NbMessages = nbMessages.GetValueOrDefault(u.Id),
            EstMoi = u.Id == MonId
        }).ToList();

        return View(lignes);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Valider(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.Valide = true;
        await _userManager.UpdateAsync(user);
        TempData["Succes"] = $"L'inscription de {user.UserName} est validée.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactiver(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == MonId) return Refuser("Vous ne pouvez pas désactiver votre propre compte.");

        user.Actif = false;
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user); // déconnecte l'utilisateur s'il est en ligne
        TempData["Succes"] = $"Le compte de {user.UserName} est désactivé.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactiver(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.Actif = true;
        await _userManager.UpdateAsync(user);
        TempData["Succes"] = $"Le compte de {user.UserName} est réactivé.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Promouvoir(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (!user.Valide) return Refuser("Validez d'abord l'inscription de cet utilisateur.");

        await _userManager.AddToRoleAsync(user, RolesForum.Moderateur);
        TempData["Succes"] = $"{user.UserName} est maintenant modérateur.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retrograder(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == MonId) return Refuser("Vous ne pouvez pas vous retirer vous-même le rôle de modérateur.");

        await _userManager.RemoveFromRoleAsync(user, RolesForum.Moderateur);
        TempData["Succes"] = $"{user.UserName} n'est plus modérateur.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == MonId) return Refuser("Vous ne pouvez pas supprimer votre propre compte.");

        if (await _db.Posts.AnyAsync(p => p.AuteurId == id))
            return Refuser("Cet utilisateur a publié des messages : désactivez son compte plutôt que de le supprimer.");

        await _userManager.DeleteAsync(user);
        TempData["Succes"] = $"Le compte de {user.UserName} est supprimé.";
        return RedirectToAction(nameof(Utilisateurs));
    }

    private IActionResult Refuser(string message)
    {
        TempData["Erreur"] = message;
        return RedirectToAction(nameof(Utilisateurs));
    }
}
