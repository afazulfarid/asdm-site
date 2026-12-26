using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

/// <summary>Ce que le bureau saisit pour créer un projet. Les textes peuvent être vides : le Domaine les vérifie.</summary>
public sealed record CreerProjetCommande(string? Titre, string? Resume, string? Description, DomaineProjet Domaine);

/// <summary>
/// Cas d'usage admin : créer un projet (en brouillon).
/// </summary>
/// <remarks>
/// Rôle de la couche Application : orchestrer. Le Domaine vérifie le projet lui-même ;
/// ici on vérifie ce qu'un projet seul ne peut pas savoir (une autre fiche a-t-elle déjà cette adresse ?),
/// puis on enregistre.
/// </remarks>
public sealed class CreerProjet(IProjetReader lecture, IProjetWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerProjetCommande commande, CancellationToken annulation)
    {
        Resultat<Projet> creation = Resultat.Capturer(
            () => Projet.Creer(commande.Titre, commande.Resume, commande.Description, commande.Domaine));

        if (creation.Valeur is not { } projet)
        {
            return Resultat.Echec<Guid>(creation.Erreur!);
        }

        if (await lecture.SlugExisteAsync(projet.Slug, saufProjet: null, annulation))
        {
            return Resultat.Echec<Guid>(Erreur.Conflit(
                $"Un projet utilise déjà l'adresse « {projet.Slug} ». Choisissez un titre un peu différent."));
        }

        ecriture.Ajouter(projet);
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes(projet.Id);
    }
}