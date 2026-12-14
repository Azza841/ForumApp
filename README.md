# Forum - Mini-projet Programmation .NET / C# (Polytechnique Internationale)

Application de forum de discussion réalisée avec **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core** (SQLite) et **ASP.NET Core Identity**.

## Lancer le projet

1. Installer le **SDK .NET 10** (et Visual Studio 2026 / 2022 récent avec la charge « ASP.NET et développement web »).
2. Ouvrir le dossier avec Visual Studio (`ForumApp.csproj`) et appuyer sur **F5**, ou en ligne de commande :
   ```
   dotnet restore
   dotnet run
   ```
3. Ouvrir l'adresse affichée (par défaut `https://localhost:7080`).

La base de données `forum.db` est **créée automatiquement** au premier lancement, avec des données de départ.
Si vous modifiez les modèles, supprimez simplement le fichier `forum.db` pour la régénérer.

### Comptes de démonstration

| Pseudonyme | Mot de passe  | Rôle                    |
|------------|---------------|-------------------------|
| `admin`    | `Admin123!`   | Modérateur (super-utilisateur) |
| `visiteur` | `Visiteur123!`| Utilisateur simple      |

## Fonctionnalités (par rapport à l'énoncé)

| Énoncé | Où c'est fait |
|--------|---------------|
| Accueil : liste des thèmes (et de leurs forums) | `HomeController.Index` |
| Clic sur un forum : discussions classées par dernier message (ordre inverse) | `ForumsController.Details` + `PostQueries.VersResumes` |
| Deux types d'utilisateurs : simples / modérateurs | Rôle Identity `Moderateur` (`RolesForum`) |
| Inscription (pseudo, mot de passe, e-mail) **validée par un modérateur** | `AccountController.Register` / `Login` (champ `Valide`), `AdminController.Valider` |
| Profil : avatar, signature, changement de mot de passe | `AccountController.Profil` / `ChangerMotDePasse` |
| Écrire, répondre, modifier ses messages ; date et signature automatiques | `DiscussionsController` (`Create`, `Reply`, `Edit`) |
| Fenêtre des messages non lus + marquer comme lu (archivage automatique) | `MessagesController` (`NonLus`, `MarquerLu`, `Archives`) |
| Parcourir ou rechercher par mots-clés | `HomeController.Recherche` |
| Abonnement / désabonnement à une discussion | `DiscussionsController.Subscribe` / `Unsubscribe` / `Abonnements` |
| Modérateur : administrer les utilisateurs, supprimer tout message, gérer thèmes et forums | `AdminController`, `ThemesController`, `ForumsController`, `SuppressionService` |
| Utilisateur simple : ne modifie/supprime que ses propres messages | `DiscussionsController.PeutGerer` |

## Diagramme de classes amélioré

Améliorations par rapport à la proposition de l'énoncé : le mot de passe est géré par Identity (haché, jamais stocké en clair),
les rôles remplacent le booléen `admin`, les réponses référencent leur sujet (`FilId`) et le message cité (`ParentId`),
les abonnements et le suivi de lecture sont des classes d'association avec clés composées, et les classes « métier » ne contiennent plus de méthodes d'accès aux données (elles sont dans les contrôleurs et services).

```mermaid
classDiagram
    class ApplicationUser {
        +string Id
        +string UserName  «pseudonyme»
        +string Email
        +string PasswordHash
        +string CheminAvatar
        +string Signature
        +bool Valide
        +bool Actif
        +DateTime DateInscription
    }
    class Theme {
        +int Id
        +string Titre
        +string Description
    }
    class Forum {
        +int Id
        +string Titre
        +string Description
        +DateTime DateCreation
        +int ThemeId
    }
    class Post {
        +int Id
        +string Titre
        +string Message
        +string MotsCles
        +DateTime DateCreation
        +DateTime DateModification
        +bool EstSujet
        +int ForumId
        +string AuteurId
        +int FilId
        +int ParentId
    }
    class SuiviMessage {
        +int PostId
        +string UtilisateurId
        +bool Lu
        +bool Archive
    }
    class Abonnement {
        +int SujetId
        +string UtilisateurId
        +DateTime DateAbonnement
    }
    Theme "1" --> "*" Forum : contient
    Forum "1" --> "*" Post : contient
    ApplicationUser "1" --> "*" Post : écrit
    Post "1" --> "*" Post : réponses (FilId)
    Post "1" --> "*" Post : citée par (ParentId)
    ApplicationUser "1" --> "*" SuiviMessage : lit
    Post "1" --> "*" SuiviMessage
    ApplicationUser "1" --> "*" Abonnement : suit
    Post "1" --> "*" Abonnement : sujet suivi
```

## Architecture (MVC)

```
Models/        classes métier + tables (Theme, Forum, Post, ApplicationUser, SuiviMessage, Abonnement)
Data/          ApplicationDbContext (accès à la base), DbInitializer (données de départ), PostQueries
ViewModels/    classes qui transportent les données entre contrôleurs et vues (et valident les formulaires)
Controllers/   Home, Account, Forums, Themes, Discussions, Messages, Admin
Services/      SuppressionService (suppressions en cascade), messages d'erreur Identity en français
Views/         pages Razor (.cshtml) + partials (_Post, _ListeDiscussions) + layout
ViewComponents/ badge « messages non lus » de la barre de navigation
Program.cs     configuration : base, Identity, MVC, pipeline HTTP
```

### Idées clés à retenir pour la soutenance

- **MVC** : le *contrôleur* reçoit la requête, interroge la base via le *DbContext* (modèle), puis envoie un *ViewModel* à la *vue* qui fabrique le HTML.
- **Entity Framework / LINQ** : on écrit des requêtes en C# (`Where`, `Select`, `OrderBy`), EF les traduit en SQL.
- **Identity** : gère inscription, hachage des mots de passe, cookies de connexion et rôles. `[Authorize]` protège une action, `[Authorize(Roles = "Moderateur")]` la réserve aux modérateurs.
- **Anti-forgery** (`[ValidateAntiForgeryToken]`) : protège les formulaires POST contre les attaques CSRF. Les tag helpers (`asp-action`, `asp-for`) ajoutent le jeton automatiquement.
- **Un sujet et ses réponses sont la même table** `Posts` : `EstSujet = true` pour un sujet ; `FilId` pointe vers le sujet pour une réponse.
- **Message non lu** = message d'un autre auteur sans ligne `SuiviMessage` avec `Lu = true` pour l'utilisateur ; le marquer lu crée la ligne (et l'archive).
- **Suppression** : les messages se référencent entre eux, `SuppressionService` supprime dans le bon ordre, dans une transaction.
