using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ForumApp.ViewModels;

// ---------- Page d'accueil ----------
public class ThemeAccueilVm
{
    public int Id { get; set; }
    public string Titre { get; set; } = "";
    public string? Description { get; set; }
    public List<ForumResume> Forums { get; set; } = new();
}

public class ForumResume
{
    public int Id { get; set; }
    public string Titre { get; set; } = "";
    public string? Description { get; set; }
    public int NbSujets { get; set; }
    public int NbMessages { get; set; }
    public DateTime? DernierMessage { get; set; }
}

// ---------- Liste de discussions ----------
public class DiscussionResume
{
    public int Id { get; set; }
    public string Titre { get; set; } = "";
    public string Auteur { get; set; } = "";
    public int ForumId { get; set; }
    public string? ForumTitre { get; set; }
    public DateTime DateCreation { get; set; }
    public int NbReponses { get; set; }
    public DateTime DateDernierMessage { get; set; }
}

public class ForumDetailsVm
{
    public int ForumId { get; set; }
    public string Titre { get; set; } = "";
    public string? Description { get; set; }
    public string ThemeTitre { get; set; } = "";
    public List<DiscussionResume> Discussions { get; set; } = new();
}

public class RechercheVm
{
    public string? Terme { get; set; }
    public List<DiscussionResume> Resultats { get; set; } = new();
}

// ---------- Une discussion ----------
public class PostVm
{
    public int Id { get; set; }
    public bool EstSujet { get; set; }
    public string? Titre { get; set; }
    public string Message { get; set; } = "";
    public string? MotsCles { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public string AuteurPseudo { get; set; } = "?";
    public string? AuteurAvatar { get; set; }
    public string? AuteurSignature { get; set; }
    public int? ParentId { get; set; }
    public string? ParentAuteur { get; set; }
    public bool PeutGerer { get; set; }
}

public class DiscussionDetailsVm
{
    public int SujetId { get; set; }
    public int ForumId { get; set; }
    public string ForumTitre { get; set; } = "";
    public string ThemeTitre { get; set; } = "";
    public PostVm Sujet { get; set; } = new();
    public List<PostVm> Reponses { get; set; } = new();
    public bool EstAbonne { get; set; }

    // Pré-remplissage du formulaire de réponse
    public int? ParentId { get; set; }
    public string? ParentAuteur { get; set; }
}

public class ReponseVm
{
    public int SujetId { get; set; }
    public int? ParentId { get; set; }

    [Required(ErrorMessage = "Le message ne peut pas être vide.")]
    public string Message { get; set; } = string.Empty;
}

public class SujetFormVm
{
    public int ForumId { get; set; }
    public string? ForumTitre { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le titre ne doit pas dépasser 150 caractères.")]
    [Display(Name = "Titre du sujet")]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le message est obligatoire.")]
    [Display(Name = "Message")]
    public string Message { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "200 caractères maximum.")]
    [Display(Name = "Mots-clés (séparés par des espaces)")]
    public string? MotsCles { get; set; }
}

public class ModifierPostVm
{
    public int Id { get; set; }
    public bool EstSujet { get; set; }

    [StringLength(150, ErrorMessage = "Le titre ne doit pas dépasser 150 caractères.")]
    [Display(Name = "Titre du sujet")]
    public string? Titre { get; set; }

    [Required(ErrorMessage = "Le message ne peut pas être vide.")]
    [Display(Name = "Message")]
    public string Message { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "200 caractères maximum.")]
    [Display(Name = "Mots-clés (séparés par des espaces)")]
    public string? MotsCles { get; set; }
}

// ---------- Messages non lus / archives ----------
public class MessageListeVm
{
    public int Id { get; set; }
    public int SujetId { get; set; }
    public string TitreSujet { get; set; } = "";
    public string Auteur { get; set; } = "";
    public string Extrait { get; set; } = "";
    public DateTime Date { get; set; }
    public bool EstReponse { get; set; }
}

public class MessagesVm
{
    public List<MessageListeVm> Messages { get; set; } = new();
    public bool AbonnementsSeulement { get; set; }
}

// ---------- Administration ----------
public class ThemeFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    [Display(Name = "Titre")]
    public string Titre { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "300 caractères maximum.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}

public class ForumFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    [Display(Name = "Titre")]
    public string Titre { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "300 caractères maximum.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Thème")]
    public int ThemeId { get; set; }

    [ValidateNever]
    public IEnumerable<SelectListItem> Themes { get; set; } = new List<SelectListItem>();
}

public class UtilisateurLigneVm
{
    public string Id { get; set; } = "";
    public string Pseudonyme { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTime DateInscription { get; set; }
    public bool Valide { get; set; }
    public bool Actif { get; set; }
    public bool EstModerateur { get; set; }
    public int NbMessages { get; set; }
    public bool EstMoi { get; set; }
}
