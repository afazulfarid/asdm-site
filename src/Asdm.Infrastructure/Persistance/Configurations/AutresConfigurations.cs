using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Contact;
using Asdm.Domain.Evenements;
using Asdm.Domain.Partenaires;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Asdm.Infrastructure.Persistance.Configurations;

internal sealed class ActualiteConfiguration : IEntityTypeConfiguration<Actualite>
{
    public void Configure(EntityTypeBuilder<Actualite> builder)
    {
        builder.ToTable("Actualites");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Titre).HasMaxLength(Actualite.TitreLongueurMax);
        builder.Property(a => a.Slug).HasConversion(Convertisseurs.Slug).HasMaxLength(Domain.Valeurs.Slug.LongueurMax);
        builder.HasIndex(a => a.Slug).IsUnique();
        builder.Property(a => a.Contenu).HasMaxLength(Actualite.ContenuLongueurMax);
        builder.HasIndex(a => new { a.Statut, a.PublieLe });
    }
}

internal sealed class EvenementConfiguration : IEntityTypeConfiguration<Evenement>
{
    public void Configure(EntityTypeBuilder<Evenement> builder)
    {
        builder.ToTable("Evenements");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Titre).HasMaxLength(Evenement.TitreLongueurMax);
        builder.Property(e => e.Lieu).HasMaxLength(Evenement.LieuLongueurMax);
        builder.Property(e => e.Tarif).HasMaxLength(Evenement.TarifLongueurMax);
        builder.Property(e => e.Description).HasMaxLength(Evenement.DescriptionLongueurMax);
        // Lien facultatif : EF Core n'appelle jamais le convertisseur pour une valeur nulle (colonne NULL).
        builder.Property(e => e.LienInscription)
            .HasConversion((ValueConverter)Convertisseurs.LienHelloAsso)
            .HasMaxLength(Domain.Valeurs.LienHelloAsso.LongueurMax);
        builder.HasIndex(e => new { e.Statut, e.Debut });
    }
}

internal sealed class CampagneConfiguration : IEntityTypeConfiguration<Campagne>
{
    public void Configure(EntityTypeBuilder<Campagne> builder)
    {
        builder.ToTable("Campagnes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nom).HasMaxLength(Campagne.NomLongueurMax);
        builder.Property(c => c.Description).HasMaxLength(Campagne.DescriptionLongueurMax);
        builder.Property(c => c.Lien)
            .HasConversion(Convertisseurs.LienHelloAsso)
            .HasMaxLength(Domain.Valeurs.LienHelloAsso.LongueurMax);
        builder.Property(c => c.Objectif).HasConversion(Convertisseurs.Montant).HasPrecision(12, 2);

        // Le compteur est un objet-valeur : ses champs sont rangés dans des colonnes de la même table
        // (« type complexe » d'EF Core), sans table ni identifiant à lui.
        builder.ComplexProperty(c => c.Compteur, compteur =>
        {
            compteur.Property(x => x.MontantCollecte)
                .HasConversion(Convertisseurs.Montant)
                .HasPrecision(12, 2)
                .HasColumnName("MontantCollecte");
            compteur.Property(x => x.Participants).HasColumnName("Participants");
            compteur.Property(x => x.MisAJourLe).HasColumnName("CompteurMisAJourLe");
        });
    }
}

internal sealed class PartenaireConfiguration : IEntityTypeConfiguration<Partenaire>
{
    public void Configure(EntityTypeBuilder<Partenaire> builder)
    {
        builder.ToTable("Partenaires");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Nom).HasMaxLength(Partenaire.NomLongueurMax);
        builder.Property(p => p.Logo).HasMaxLength(500);
        builder.Property(p => p.SiteWeb).HasMaxLength(500);
    }
}

internal sealed class MessageContactConfiguration : IEntityTypeConfiguration<MessageContact>
{
    public void Configure(EntityTypeBuilder<MessageContact> builder)
    {
        builder.ToTable("MessagesContact");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Nom).HasMaxLength(MessageContact.NomLongueurMax);
        builder.Property(m => m.Email).HasConversion(Convertisseurs.Email).HasMaxLength(Domain.Valeurs.Email.LongueurMax);
        builder.Property(m => m.Message).HasMaxLength(MessageContact.MessageLongueurMax);
        // Propriétés en lecture seule ({ get; }) : EF Core ne les prend que si on les cite explicitement.
        builder.Property(m => m.Sujet);
        builder.Property(m => m.RecuLe);
        builder.HasIndex(m => m.RecuLe); // tri de la liste et suppression RGPD par date
    }
}