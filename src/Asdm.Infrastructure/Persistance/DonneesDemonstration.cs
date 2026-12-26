using Asdm.Domain.Campagnes;

using Microsoft.EntityFrameworkCore;

namespace Asdm.Infrastructure.Persistance;

/// <summary>
/// Données de DÉMONSTRATION pour le développement en local : les deux campagnes d'exemple de la maquette.
/// Montants fictifs, liens vers le bac à sable HelloAsso. Jamais utilisé en production (l'API ne l'appellera
/// qu'en environnement Development, au module 6).
/// </summary>
public static class DonneesDemonstration
{
    private const string LienBacASable = "https://www.helloasso-sandbox.com/associations/asdm-demo";

    public static async Task RemplirAsync(AsdmDbContext db, DateTimeOffset maintenant, CancellationToken annulation)
    {
        if (await db.Campagnes.AnyAsync(annulation))
        {
            return; // déjà rempli : on ne double jamais les données
        }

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

        db.Campagnes.AddRange(fonds, soiree);
        await db.SaveChangesAsync(annulation);
    }
}