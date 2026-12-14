using ForumApp.Models;
using ForumApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ForumApp.Controllers;

public class AccountController : Controller
{
    private static readonly string[] ExtensionsAvatar = { ".png", ".jpg", ".jpeg", ".gif", ".webp" };
    private const long TailleMaxAvatar = 2 * 1024 * 1024; // 2 Mo

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IWebHostEnvironment _env;

    public AccountController(UserManager<ApplicationUser> userManager,
                             SignInManager<ApplicationUser> signInManager,
                             IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _env = env;
    }

    // ---------------- Inscription ----------------
    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        // Le compte est créé NON validé : un modérateur doit l'approuver
        var user = new ApplicationUser
        {
            UserName = vm.Pseudonyme.Trim(),
            Email = vm.Email.Trim(),
            Valide = false,
            Actif = true
        };

        var resultat = await _userManager.CreateAsync(user, vm.MotDePasse);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors)
                ModelState.AddModelError(string.Empty, erreur.Description);
            return View(vm);
        }

        return RedirectToAction(nameof(InscriptionEnAttente));
    }

    public IActionResult InscriptionEnAttente() => View();

    // ---------------- Connexion / déconnexion ----------------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginVm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var user = await _userManager.FindByNameAsync(vm.Pseudonyme);
        if (user == null || !await _userManager.CheckPasswordAsync(user, vm.MotDePasse))
        {
            ModelState.AddModelError(string.Empty, "Pseudonyme ou mot de passe incorrect.");
            return View(vm);
        }

        if (!user.Valide)
        {
            ModelState.AddModelError(string.Empty, "Votre inscription n'a pas encore été validée par un modérateur.");
            return View(vm);
        }

        if (!user.Actif)
        {
            ModelState.AddModelError(string.Empty, "Ce compte a été désactivé par un modérateur.");
            return View(vm);
        }

        await _signInManager.SignInAsync(user, vm.SeSouvenirDeMoi);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    // ---------------- Profil ----------------
    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();
        return View(VersProfilVm(user));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilVm vm)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        string? nomFichier = null;
        if (vm.FichierAvatar is { Length: > 0 })
        {
            var extension = Path.GetExtension(vm.FichierAvatar.FileName).ToLowerInvariant();
            if (!ExtensionsAvatar.Contains(extension))
                ModelState.AddModelError(nameof(vm.FichierAvatar), "Format non accepté (png, jpg, gif ou webp).");
            else if (vm.FichierAvatar.Length > TailleMaxAvatar)
                ModelState.AddModelError(nameof(vm.FichierAvatar), "L'image dépasse 2 Mo.");
            else
                nomFichier = Guid.NewGuid().ToString("N") + extension;
        }

        if (!ModelState.IsValid)
        {
            var retour = VersProfilVm(user);
            retour.Signature = vm.Signature;
            return View(retour);
        }

        if (nomFichier != null)
        {
            var dossier = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(dossier);

            await using (var flux = System.IO.File.Create(Path.Combine(dossier, nomFichier)))
                await vm.FichierAvatar!.CopyToAsync(flux);

            // Supprimer l'ancien avatar
            if (!string.IsNullOrEmpty(user.CheminAvatar))
            {
                var ancien = Path.Combine(dossier, user.CheminAvatar);
                if (System.IO.File.Exists(ancien)) System.IO.File.Delete(ancien);
            }
            user.CheminAvatar = nomFichier;
        }

        user.Signature = string.IsNullOrWhiteSpace(vm.Signature) ? null : vm.Signature.Trim();
        await _userManager.UpdateAsync(user);

        TempData["Succes"] = "Votre profil a été mis à jour.";
        return RedirectToAction(nameof(Profil));
    }

    // ---------------- Changement de mot de passe ----------------
    [Authorize, HttpGet]
    public IActionResult ChangerMotDePasse() => View(new ChangerMotDePasseVm());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerMotDePasse(ChangerMotDePasseVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return NotFound();

        var resultat = await _userManager.ChangePasswordAsync(user, vm.AncienMotDePasse, vm.NouveauMotDePasse);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors)
                ModelState.AddModelError(string.Empty, erreur.Description);
            return View(vm);
        }

        await _signInManager.RefreshSignInAsync(user); // reste connecté après le changement
        TempData["Succes"] = "Votre mot de passe a été modifié.";
        return RedirectToAction(nameof(Profil));
    }

    private static ProfilVm VersProfilVm(ApplicationUser user) => new()
    {
        Pseudonyme = user.UserName,
        Email = user.Email,
        CheminAvatar = user.CheminAvatar,
        Signature = user.Signature
    };
}
