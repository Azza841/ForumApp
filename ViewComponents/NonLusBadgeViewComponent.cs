using System.Security.Claims;
using ForumApp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.ViewComponents;

/// <summary>Petit badge « nombre de messages non lus » affiché dans la barre de navigation.</summary>
public class NonLusBadgeViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public NonLusBadgeViewComponent(ApplicationDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var uid = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (uid == null) return Content(string.Empty);

        var nombre = await _db.Posts.CountAsync(p => p.AuteurId != uid &&
                                                     !p.Suivis.Any(s => s.UtilisateurId == uid && s.Lu));
        return View(nombre);
    }
}
