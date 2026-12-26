using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

public sealed record ModifierProjetCommande(
    Guid Id, string? Titre, string? Resume, string? Description, DomaineProjet Domaine);

/// <summary>Cas d'usage admin : modifier les textes d'un projet.</summary>
public sealed class ModifierProjet(IProjetReader lecture, IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(ModifierProjetCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(commande.Id, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        Resultat modification = Resultat.Capturer(
            () => projet.Modifier(commande.Titre, commande.Resume, commande.Description, commande.Domaine));

        if (!modification.EstReussi)
        {
            return modification;
        }

        // Un brouillon change d'adresse avec son titre : elle doit rester unique.
        if (await lecture.SlugExisteAsync(projet.Slug, projet.Id, annulation))
        {
            // On n'enregistre pas : la modification faite en mémoire est simplement abandonnée.
            return Resultat.Echec(Erreur.Conflit(
                $"Un autre projet utilise déjà l'adresse « {projet.Slug} ». Choisissez un titre un peu différent."));
        }

        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}