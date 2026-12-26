using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Valeurs;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Campagnes;

/// <summary>Cas d'usage public : les campagnes à afficher (accueil, page Soutenir).</summary>
/// <remarks>
/// Mises en cache (<see cref="CachePublic"/>) : l'accueil est la page la plus visitée.
/// Une mise à jour du compteur HelloAsso (module 9) efface l'entrée, comme toute modification.
/// </remarks>
public sealed class ConsulterCampagnes(ICampagneReader lecture, HybridCache cache)
{
    private static readonly string[] Tags = [CachePublic.TagCampagnes];

    public async Task<IReadOnlyList<CampagneDto>> ListerActivesAsync(CancellationToken annulation) =>
        await cache.GetOrCreateAsync(
            "campagnes:actives",
            async a => await lecture.ListerActivesAsync(a),
            CachePublic.Options,
            Tags,
            annulation);
}

public sealed record CreerCampagneCommande(
    TypeCampagne Type, string? Nom, string? Description, string? Lien, decimal? ObjectifEnEuros);

/// <summary>Cas d'usage admin : enregistrer une campagne créée sur HelloAsso (on colle son lien).</summary>
public sealed class CreerCampagne(ICampagneWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerCampagneCommande commande, CancellationToken annulation)
    {
        Resultat<Campagne> creation = Resultat.Capturer(() => Campagne.Creer(
            commande.Type, commande.Nom, commande.Description, commande.Lien, commande.ObjectifEnEuros));

        if (creation.Valeur is not { } campagne)
        {
            return Resultat.Echec<Guid>(creation.Erreur!);
        }

        ecriture.Ajouter(campagne);
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes(campagne.Id);
    }
}

/// <summary>
/// Cas d'usage admin : mettre une campagne à la une de l'accueil.
/// </summary>
/// <remarks>
/// Règle « une seule campagne à la une » : elle concerne PLUSIEURS campagnes, donc aucune campagne
/// seule ne peut la vérifier. C'est exactement le rôle de la couche Application :
/// on retire l'ancienne de la une, on met la nouvelle, et on enregistre le tout en une fois.
/// </remarks>
public sealed class MettreCampagneEnAvant(ICampagneWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } campagne)
        {
            return Resultat.Echec(Erreurs.CampagneIntrouvable);
        }

        Resultat miseEnAvant = Resultat.Capturer(campagne.MettreEnAvant);
        if (!miseEnAvant.EstReussi)
        {
            return miseEnAvant;
        }

        foreach (Campagne autre in await ecriture.ListerMisesEnAvantAsync(annulation))
        {
            if (autre.Id != campagne.Id)
            {
                autre.RetirerDeLaUne();
            }
        }

        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}

/// <summary>Cas d'usage admin : clôturer une campagne terminée (elle disparaît du site).</summary>
public sealed class CloturerCampagne(ICampagneWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } campagne)
        {
            return Resultat.Echec(Erreurs.CampagneIntrouvable);
        }

        campagne.Cloturer();
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}

/// <param name="Le">Instant auquel HelloAsso a calculé ces chiffres.</param>
public sealed record MettreAJourCompteurCommande(Guid CampagneId, decimal MontantEnEuros, int Participants, DateTimeOffset Le);

/// <summary>
/// Cas d'usage technique : enregistrer les chiffres lus chez HelloAsso.
/// Appelé au module 9 par la lecture régulière de l'API HelloAsso et par ses notifications (webhooks).
/// </summary>
public sealed class MettreAJourCompteurCampagne(ICampagneWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    /// <returns>En cas de succès, <c>true</c> si le compteur a changé (des chiffres plus anciens sont ignorés).</returns>
    public async Task<Resultat<bool>> ExecuterAsync(MettreAJourCompteurCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(commande.CampagneId, annulation) is not { } campagne)
        {
            return Resultat.Echec<bool>(Erreurs.CampagneIntrouvable);
        }

        Resultat<bool> miseAJour = Resultat.Capturer(() => campagne.MettreAJourCompteur(
            Montant.EnEuros(commande.MontantEnEuros), commande.Participants, commande.Le));

        if (miseAJour.Valeur)
        {
            await uniteDeTravail.EnregistrerAsync(annulation); // rien à enregistrer si rien n'a changé
        }

        return miseAJour;
    }
}
/// <summary>Cas d'usage admin : la liste complète des campagnes.</summary>
public sealed class ConsulterCampagnesAdmin(ICampagneAdminReader lecture)
{
    public Task<IReadOnlyList<CampagneAdmin>> ListerAsync(CancellationToken annulation) =>
        lecture.ListerToutesAsync(annulation);
}

/// <summary>Cas d'usage admin : corriger une campagne (nom, description, lien HelloAsso, objectif).</summary>
public sealed class ModifierCampagne(ICampagneWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CreerCampagneCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } campagne)
        {
            return Resultat.Echec(Erreurs.CampagneIntrouvable);
        }

        Resultat modification = Resultat.Capturer(() => campagne.Modifier(
            commande.Type, commande.Nom, commande.Description, commande.Lien, commande.ObjectifEnEuros));
        if (modification.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return modification;
    }
}