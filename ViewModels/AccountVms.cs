using System.ComponentModel.DataAnnotations;

namespace ForumApp.ViewModels;

public class RegisterVm
{
    [Required(ErrorMessage = "Le pseudonyme est obligatoire.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Le pseudonyme doit contenir entre 3 et 30 caractères.")]
    [Display(Name = "Pseudonyme")]
    public string Pseudonyme { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le mot de passe")]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    public string ConfirmerMotDePasse { get; set; } = string.Empty;
}

public class LoginVm
{
    [Required(ErrorMessage = "Le pseudonyme est obligatoire.")]
    [Display(Name = "Pseudonyme")]
    public string Pseudonyme { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Display(Name = "Se souvenir de moi")]
    public bool SeSouvenirDeMoi { get; set; }
}

public class ProfilVm
{
    // Affichage seulement (non modifiables ici)
    public string? Pseudonyme { get; set; }
    public string? Email { get; set; }
    public string? CheminAvatar { get; set; }

    [StringLength(200, ErrorMessage = "La signature ne doit pas dépasser 200 caractères.")]
    [Display(Name = "Signature")]
    public string? Signature { get; set; }

    [Display(Name = "Nouvel avatar (png, jpg, gif, webp - 2 Mo max)")]
    public IFormFile? FichierAvatar { get; set; }
}

public class ChangerMotDePasseVm
{
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string AncienMotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string NouveauMotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le nouveau mot de passe")]
    [Compare(nameof(NouveauMotDePasse), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    public string ConfirmerMotDePasse { get; set; } = string.Empty;
}
