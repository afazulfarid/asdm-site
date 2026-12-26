using Asdm.Application.Abstractions;
using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Contact;
using Asdm.Domain.Evenements;
using Asdm.Domain.Partenaires;
using Asdm.Domain.Projets;
using Asdm.Infrastructure.Identite;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// La base de données vue par EF Core : une propriété par table.
/// C'est aussi l'unité de travail : EF Core suit toutes les entités chargées,
/// et <see cref="EnregistrerAsync"/> écrit tous les changements dans une seule transaction.
/// </summary>
/// <remarks>
/// Elle hérite d'<see cref="IdentityDbContext{TUser, TRole, TKey}"/> : les tables des comptes du bureau
/// (AspNetUsers, AspNetRoles…) vivent dans la même base que le contenu du site.
/// </remarks>
public sealed class AsdmDbContext(DbContextOptions<AsdmDbContext> options)
    : IdentityDbContext<Utilisateur, IdentityRole<Guid>, Guid>(options), IUniteDeTravail
{
    public DbSet<Projet> Projets => Set<Projet>();

    public DbSet<Actualite> Actualites => Set<Actualite>();

    public DbSet<Evenement> Evenements => Set<Evenement>();

    public DbSet<Campagne> Campagnes => Set<Campagne>();

    public DbSet<Partenaire> Partenaires => Set<Partenaire>();

    public DbSet<MessageContact> MessagesContact => Set<MessageContact>();

    public Task EnregistrerAsync(CancellationToken annulation) => SaveChangesAsync(annulation);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        NumeroterPhotos();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // les tables d'Identity

        // Toutes les classes IEntityTypeConfiguration de ce projet (dossier Configurations).
        builder.ApplyConfigurationsFromAssembly(typeof(AsdmDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Les enums sont stockés en texte (« Publie », « Don »…) : lisibles en base,
        // et on peut réordonner un enum sans fausser les données déjà enregistrées.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(40);
    }

    /// <summary>
    /// Une base relationnelle ne garde pas l'ordre d'une liste. Avant chaque enregistrement,
    /// on recopie la position de chaque photo dans la colonne cachée « Ordre ».
    /// </summary>
    private void NumeroterPhotos()
    {
        foreach (Projet projet in ChangeTracker.Entries<Projet>().Select(e => e.Entity))
        {
            for (int position = 0; position < projet.Photos.Count; position++)
            {
                Entry(projet.Photos[position]).Property(Configurations.ProjetConfiguration.ColonneOrdre).CurrentValue = position;
            }
        }
    }
}