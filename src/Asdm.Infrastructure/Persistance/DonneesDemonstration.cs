using Asdm.Domain.Actualites;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Projets;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// Données de DÉMONSTRATION pour le développement en local, pour voir chaque page remplie.
/// Tout est fictif et annoncé comme tel (« Exemple : … »). Les liens HelloAsso vont vers le bac à sable.
/// L'API ne l'appelle qu'en environnement Development, si <c>Demonstration:Remplir</c> vaut true.
/// </summary>
public static class DonneesDemonstration
{
    private const string LienBacASable = "https://www.helloasso-sandbox.com/associations/asdm-demo";

    /// <param name="urlSite">Adresse du site Blazor en local : la photo d'exemple est le logo qu'il sert.</param>
    public static async Task RemplirAsync(AsdmDbContext db, DateTimeOffset maintenant, Uri urlSite, CancellationToken annulation)
    {
        // Chaque sorte de contenu n'est ajoutée que si sa table est vide : relancer l'API ne double rien.
        if (!await db.Campagnes.AnyAsync(annulation))
        {
            db.Campagnes.AddRange(Campagnes(maintenant));
        }

        if (!await db.Projets.AnyAsync(annulation))
        {
            db.Projets.Add(Projet(maintenant, new Uri(urlSite, "images/logo-asdm.jpg")));
        }

        if (!await db.Actualites.AnyAsync(annulation))
        {
            db.Actualites.AddRange(Actualites(maintenant));
        }

        await db.SaveChangesAsync(annulation);
    }

    private static Campagne[] Campagnes(DateTimeOffset maintenant)
    {
        Campagne fonds = Campagne.Creer(
            TypeCampagne.Don,
            "Fonds de solidarité pour Fomboni",
            "Chaque don finance les projets de développement et l'aide aux plus démunis.",
            LienBacASable,
            objectifEnEuros: 5000);
        fonds.MettreEnAvant();
        fonds.MettreAJourCompteur(Domain.Valeurs.Montant.EnEuros(1840), 37, maintenant);

        Campagne soiree = Campagne.Creer(
            TypeCampagne.EvenementCulturel,
            "Soirée culturelle comorienne",
            "Événement ouvert à tous, billetterie gérée par HelloAsso.",
            LienBacASable,
            objectifEnEuros: null);
        soiree.MettreAJourCompteur(Domain.Valeurs.Montant.EnEuros(450), 45, maintenant);

        return [fonds, soiree];
    }

    private static Projet Projet(DateTimeOffset maintenant, Uri photo)
    {
        Projet projet = Domain.Projets.Projet.Creer(
            "Exemple : une bibliothèque pour l'école primaire",
            "Projet fictif, pour voir une fiche projet remplie en développement.",
            "Ce projet n'existe pas : il sert seulement à tester le site en local.\n\n"
            + "Une vraie fiche présentera le besoin identifié avec les habitants de Fomboni, "
            + "les partenaires du projet, son budget et son avancement, avec des photos.",
            DomaineProjet.Education);
        projet.AjouterPhoto(photo, "Logo de l'ASDM (image d'exemple)");
        projet.Publier(maintenant.AddDays(-3));
        return projet;
    }

    private static Actualite[] Actualites(DateTimeOffset maintenant)
    {
        Actualite site = Actualite.Creer(
            "Exemple : le nouveau site de l'association se construit",
            "Actualité fictive, pour tester la page Événements et actualités en local.\n\n"
            + "Les vraies actualités seront publiées par le bureau depuis l'espace admin : avancée des projets, "
            + "comptes rendus d'assemblée générale, retours sur les soirées culturelles.");
        site.Publier(maintenant.AddDays(-1));

        Actualite assemblee = Actualite.Creer(
            "Exemple : compte rendu d'une assemblée générale",
            "Deuxième actualité fictive. Elle est plus ancienne : elle s'affiche après la première.");
        assemblee.Publier(maintenant.AddDays(-20));

        return [site, assemblee];
    }
}