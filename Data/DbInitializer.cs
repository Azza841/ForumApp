using ForumApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Data;

/// <summary>Crée la base au premier lancement et ajoute quelques données de départ.</summary>
public static class DbInitializer
{
    public static async Task InitialiserAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.EnsureCreatedAsync();

        if (!await roleManager.RoleExistsAsync(RolesForum.Moderateur))
            await roleManager.CreateAsync(new IdentityRole(RolesForum.Moderateur));

        // Compte modérateur par défaut
        var admin = await userManager.FindByNameAsync("admin");
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = "admin",
                Email = "admin@forum.local",
                EmailConfirmed = true,
                Valide = true,
                Actif = true,
                Signature = "Modérateur du forum"
            };
            var resultat = await userManager.CreateAsync(admin, "Admin123!");
            if (resultat.Succeeded)
                await userManager.AddToRoleAsync(admin, RolesForum.Moderateur);
        }

        // Compte utilisateur simple de démonstration
        var demo = await userManager.FindByNameAsync("visiteur");
        if (demo == null)
        {
            demo = new ApplicationUser
            {
                UserName = "visiteur",
                Email = "visiteur@forum.local",
                EmailConfirmed = true,
                Valide = true,
                Actif = true
            };
            await userManager.CreateAsync(demo, "Visiteur123!");
        }

        // Thèmes, forums et un premier sujet
        if (!await db.Themes.AnyAsync())
        {
            var general = new Theme { Titre = "Général", Description = "Présentations et annonces" };
            var prog = new Theme { Titre = "Programmation", Description = "Questions et entraide entre développeurs" };

            general.Forums.Add(new Forum { Titre = "Présentations", Description = "Présentez-vous à la communauté" });
            general.Forums.Add(new Forum { Titre = "Annonces", Description = "Nouveautés du forum" });

            var dotnet = new Forum { Titre = ".NET et C#", Description = "ASP.NET Core, Entity Framework, C#..." };
            prog.Forums.Add(dotnet);
            prog.Forums.Add(new Forum { Titre = "Web", Description = "HTML, CSS, JavaScript" });

            db.Themes.AddRange(general, prog);
            await db.SaveChangesAsync();

            var sujet = new Post
            {
                Titre = "Bienvenue sur le forum !",
                Message = "Ceci est le premier sujet. N'hésitez pas à poser vos questions sur .NET.",
                MotsCles = "bienvenue dotnet",
                EstSujet = true,
                ForumId = dotnet.Id,
                AuteurId = admin.Id
            };
            db.Posts.Add(sujet);
            await db.SaveChangesAsync();

            db.Posts.Add(new Post
            {
                Message = "Merci, ravi d'être ici !",
                EstSujet = false,
                ForumId = dotnet.Id,
                FilId = sujet.Id,
                ParentId = sujet.Id,
                AuteurId = demo.Id
            });
            await db.SaveChangesAsync();
        }
    }
}
