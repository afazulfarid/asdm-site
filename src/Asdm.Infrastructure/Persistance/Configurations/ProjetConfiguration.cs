using Asdm.Domain.Projets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Asdm.Infrastructure.Persistance.Configurations;

/// <summary>
/// Table Projets et sa table de photos. Toute la « tuyauterie » SQL est ici :
/// le Domaine ne contient aucun attribut ni aucune trace d'EF Core.
/// </summary>
internal sealed class ProjetConfiguration : IEntityTypeConfiguration<Projet>
{
    /// <summary>Colonne cachée (« shadow property ») : elle existe en base mais pas dans la classe Photo.</summary>
    public const string ColonneOrdre = "Ordre";

    public void Configure(EntityTypeBuilder<Projet> builder)
    {
        builder.ToTable("Projets");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever(); // l'identifiant vient du Domaine (Guid v7)

        builder.Property(p => p.Titre).HasMaxLength(Projet.TitreLongueurMax);
        builder.Property(p => p.Slug).HasConversion(Convertisseurs.Slug).HasMaxLength(Domain.Valeurs.Slug.LongueurMax);
        builder.HasIndex(p => p.Slug).IsUnique(); // filet de sécurité : deux projets ne peuvent pas avoir la même adresse
        builder.Property(p => p.Resume).HasMaxLength(Projet.ResumeLongueurMax);
        builder.Property(p => p.Description).HasMaxLength(Projet.DescriptionLongueurMax);
        builder.HasIndex(p => new { p.Statut, p.PublieLe }); // la liste publique filtre et trie sur ces colonnes

        // Les photos : EF Core passe par le champ privé _photos (la propriété Photos est en lecture seule).
        builder.HasMany(p => p.Photos)
            .WithOne()
            .HasForeignKey("ProjetId")
            .IsRequired() // une photo appartient toujours à un projet ; retirée de la liste, elle est supprimée
            .OnDelete(DeleteBehavior.Cascade); // supprimer un projet supprime ses photos
        builder.Navigation(p => p.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class PhotoConfiguration : IEntityTypeConfiguration<Photo>
{
    public void Configure(EntityTypeBuilder<Photo> builder)
    {
        builder.ToTable("PhotosProjet");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Url).HasMaxLength(500);
        builder.Property(p => p.TexteAlternatif).HasMaxLength(Photo.TexteAlternatifLongueurMax);
        builder.Property<int>(ProjetConfiguration.ColonneOrdre);
    }
}