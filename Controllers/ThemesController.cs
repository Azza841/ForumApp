using ForumApp.Data;
using ForumApp.Models;
using ForumApp.Services;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForumApp.Controllers;

/// <summary>Gestion des thèmes (catégories) : réservée aux modérateurs.</summary>
[Authorize(Roles = RolesForum.Moderateur)]
public class ThemesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SuppressionService _suppression;

    public ThemesController(ApplicationDbContext db, SuppressionService suppression)
    {
        _db = db;
        _suppression = suppression;
    }

    [HttpGet]
    public IActionResult Create() => View("Formulaire", new ThemeFormVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ThemeFormVm vm)
    {
        if (!ModelState.IsValid) return View("Formulaire", vm);

        _db.Themes.Add(new Theme { Titre = vm.Titre.Trim(), Description = vm.Description?.Trim() });
        await _db.SaveChangesAsync();

        TempData["Succes"] = "Thème créé.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var theme = await _db.Themes.FindAsync(id);
        if (theme == null) return NotFound();
        return View("Formulaire", new ThemeFormVm { Id = theme.Id, Titre = theme.Titre, Description = theme.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ThemeFormVm vm)
    {
        if (!ModelState.IsValid) return View("Formulaire", vm);

        var theme = await _db.Themes.FindAsync(vm.Id);
        if (theme == null) return NotFound();

        theme.Titre = vm.Titre.Trim();
        theme.Description = vm.Description?.Trim();
        await _db.SaveChangesAsync();

        TempData["Succes"] = "Thème modifié.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _suppression.SupprimerThemeAsync(id);
        TempData["Succes"] = "Thème supprimé.";
        return RedirectToAction("Index", "Home");
    }
}
