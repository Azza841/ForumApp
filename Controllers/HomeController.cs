using ForumApp.Data;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    /// <summary>Page d'accueil : tous les thèmes et leurs forums.</summary>
    public async Task<IActionResult> Index()
    {
        var themes = await _db.Themes
            .OrderBy(t => t.Titre)
            .Select(t => new ThemeAccueilVm
            {
                Id = t.Id,
                Titre = t.Titre,
                Description = t.Description,
                Forums = t.Forums
                    .OrderBy(f => f.Titre)
                    .Select(f => new ForumResume
                    {
                        Id = f.Id,
                        Titre = f.Titre,
                        Description = f.Description,
                        NbSujets = f.Posts.Count(p => p.EstSujet),
                        NbMessages = f.Posts.Count(),
                        DernierMessage = f.Posts.Max(p => (DateTime?)p.DateCreation)
                    })
                    .ToList()
            })
            .ToListAsync();

        return View(themes);
    }

    /// <summary>Recherche par mots-clés (titre, message, mots-clés du sujet ou texte d'une réponse).</summary>
    public async Task<IActionResult> Recherche(string? q)
    {
        var vm = new RechercheVm { Terme = q };

        if (!string.IsNullOrWhiteSpace(q))
        {
            var sujets = _db.Posts.Where(p => p.EstSujet);

            // Chaque mot saisi doit être trouvé quelque part dans la discussion
            foreach (var mot in q.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var m = mot;
                sujets = sujets.Where(p =>
                    p.Titre!.Contains(m) ||
                    p.Message.Contains(m) ||
                    (p.MotsCles != null && p.MotsCles.Contains(m)) ||
                    p.Reponses.Any(r => r.Message.Contains(m)));
            }

            vm.Resultats = await sujets.VersResumes()
                .OrderByDescending(d => d.DateDernierMessage)
                .Take(100)
                .ToListAsync();
        }

        return View(vm);
    }

    public IActionResult Error() => View();
}
