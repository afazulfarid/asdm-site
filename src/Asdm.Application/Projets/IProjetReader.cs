using Asdm.Application.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Application.Projets;

/// <summary>
/// Lecture des projets pour le site public : renvoie directement des DTO prêts à afficher.
/// </summary>
/// <remarks>
/// Ségrégation des interfaces (le I de SOLID) : le public n'a besoin que de lire.
/// Un code qui reçoit un <see cref="IProjetReader"/> ne peut donc rien modifier, même par erreur.
/// Implémentée au module 5 avec EF Core.
/// </remarks>
public interface IProjetReader
{
    /// <summary>Les projets publiés, les plus récents d'abord.</summary>
    Task<Page<ProjetResume>> ListerPubliesAsync(int numero, int taille, CancellationToken annulation);

    /// <summary>La fiche d'un projet publié, ou <c>null</c> s'il n'existe pas ou n'est pas publié.</summary>
    Task<ProjetDetail?> TrouverPublieParSlugAsync(string slug, CancellationToken annulation);

    /// <summary>Vrai si un autre projet utilise déjà cette adresse.</summary>
    /// <param name="saufProjet">Le projet en cours de modification, qui a évidemment le droit de garder la sienne.</param>
    Task<bool> SlugExisteAsync(Slug slug, Guid? saufProjet, CancellationToken annulation);
}