using ForumApp.Data;
using ForumApp.Models;
using ForumApp.Services;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Controllers;

public class ForumsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SuppressionService _suppression;

    public ForumsController(ApplicationDbContext db, SuppressionService suppression)
    {
        _db = db;
        _suppression = suppression;
    }

    /// <summary>Liste des discussions d'un forum, de la plus récemment active à la plus ancienne.</summary>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var forum = await _db.Forums.Include(f => f.Theme).FirstOrDefaultAsync(f => f.Id == id);
        if (forum == null) return NotFound();

        var discussions = await _db.Posts
            .Where(p => p.EstSujet && p.ForumId == id)
            .VersResumes()
            .OrderByDescending(d => d.DateDernierMessage)
            .ToListAsync();

        return View(new ForumDetailsVm
        {
            ForumId = forum.Id,
            Titre = forum.Titre,
            Description = forum.Description,
            ThemeTitre = forum.Theme.Titre,
            Discussions = discussions
        });
    }

    // ---------------- Réservé aux modérateurs ----------------
    [Authorize(Roles = RolesForum.Moderateur), HttpGet]
    public async Task<IActionResult> Create(int themeId)
    {
        var vm = new ForumFormVm { ThemeId = themeId };
        await RemplirThemesAsync(vm);
        return View("Formulaire", vm);
    }

    [Authorize(Roles = RolesForum.Moderateur), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ForumFormVm vm)
    {
        if (!await _db.Themes.AnyAsync(t => t.Id == vm.ThemeId))
            ModelState.AddModelError(nameof(vm.ThemeId), "Thème inconnu.");

        if (!ModelState.IsValid)
        {
            await RemplirThemesAsync(vm);
            return View("Formulaire", vm);
        }

        _db.Forums.Add(new Forum { Titre = vm.Titre.Trim(), Description = vm.Description?.Trim(), ThemeId = vm.ThemeId });
        await _db.SaveChangesAsync();

        TempData["Succes"] = "Forum créé.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = RolesForum.Moderateur), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var forum = await _db.Forums.FindAsync(id);
        if (forum == null) return NotFound();

        var vm = new ForumFormVm { Id = forum.Id, Titre = forum.Titre, Description = forum.Description, ThemeId = forum.ThemeId };
        await RemplirThemesAsync(vm);
        return View("Formulaire", vm);
    }

    [Authorize(Roles = RolesForum.Moderateur), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ForumFormVm vm)
    {
        if (!await _db.Themes.AnyAsync(t => t.Id == vm.ThemeId))
            ModelState.AddModelError(nameof(vm.ThemeId), "Thème inconnu.");

        if (!ModelState.IsValid)
        {
            await RemplirThemesAsync(vm);
            return View("Formulaire", vm);
        }

        var forum = await _db.Forums.FindAsync(vm.Id);
        if (forum == null) return NotFound();

        forum.Titre = vm.Titre.Trim();
        forum.Description = vm.Description?.Trim();
        forum.ThemeId = vm.ThemeId;
        await _db.SaveChangesAsync();

        TempData["Succes"] = "Forum modifié.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = RolesForum.Moderateur), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _suppression.SupprimerForumAsync(id);
        TempData["Succes"] = "Forum supprimé.";
        return RedirectToAction("Index", "Home");
    }

    private async Task RemplirThemesAsync(ForumFormVm vm)
    {
        vm.Themes = await _db.Themes.OrderBy(t => t.Titre)
            .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.Titre })
            .ToListAsync();
    }
}
