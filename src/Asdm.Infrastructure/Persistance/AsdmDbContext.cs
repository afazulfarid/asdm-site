using Asdm.Application.Abstractions;
using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Contact;
using Asdm.Domain.Evenements;
using Asdm.Domain.Partenaires;
using Asdm.Domain.Projets;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// La base de données vue par EF Core : une propriété par table.
/// C'est aussi l'unité de travail : EF Core suit toutes les entités chargées,
/// et <see cref="EnregistrerAsync"/> écrit tous les changements dans une seule transaction.
/// </summary>
public sealed class AsdmDbContext(DbContextOptions<AsdmDbContext> options) : DbContext(options), IUniteDeTravail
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Toutes les classes IEntityTypeConfiguration de ce projet (dossier Configurations).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AsdmDbContext).Assembly);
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