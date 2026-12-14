using ForumApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ForumApp.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Theme> Themes => Set<Theme>();
    public DbSet<Forum> Forums => Set<Forum>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<SuiviMessage> SuivisMessages => Set<SuiviMessage>();
    public DbSet<Abonnement> Abonnements => Set<Abonnement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // indispensable : configure les tables d'Identity

        builder.Entity<Forum>()
            .HasOne(f => f.Theme).WithMany(t => t.Forums)
            .HasForeignKey(f => f.ThemeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Post>(e =>
        {
            e.HasOne(p => p.Forum).WithMany(f => f.Posts)
                .HasForeignKey(p => p.ForumId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(p => p.Auteur).WithMany(u => u.Posts)
                .HasForeignKey(p => p.AuteurId).OnDelete(DeleteBehavior.Restrict);

            // Réponse -> sujet du fil
            e.HasOne(p => p.Sujet).WithMany(p => p.Reponses)
                .HasForeignKey(p => p.FilId).OnDelete(DeleteBehavior.Restrict);

            // Réponse -> message précédent
            e.HasOne(p => p.Parent).WithMany()
                .HasForeignKey(p => p.ParentId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(p => p.DateCreation);
        });

        // Clés composées : un utilisateur a au plus une ligne par message / par sujet
        builder.Entity<SuiviMessage>(e =>
        {
            e.HasKey(s => new { s.PostId, s.UtilisateurId });
            e.HasOne(s => s.Post).WithMany(p => p.Suivis)
                .HasForeignKey(s => s.PostId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Utilisateur).WithMany()
                .HasForeignKey(s => s.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Abonnement>(e =>
        {
            e.HasKey(a => new { a.SujetId, a.UtilisateurId });
            e.HasOne(a => a.Sujet).WithMany()
                .HasForeignKey(a => a.SujetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Utilisateur).WithMany()
                .HasForeignKey(a => a.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
