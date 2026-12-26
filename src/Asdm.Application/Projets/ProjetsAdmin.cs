using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

// Côté admin, on voit TOUT : brouillons, projets publiés et archivés, avec leur statut.

/// <summary>Une ligne du tableau des projets dans l'espace admin.</summary>
public sealed record ProjetAdminResume(
    Guid Id, string Slug, string Titre, DomaineProjet Domaine, StatutPublication Statut, DateTimeOffset? PublieLe, int NombrePhotos);

/// <summary>Un projet complet, pour le formulaire de modification.</summary>
public sealed record ProjetAdmin(
    Guid Id,
    string Slug,
    string Titre,
    string Resume,
    string Description,
    DomaineProjet Domaine,
    StatutPublication Statut,
    DateTimeOffset? PublieLe,
    IReadOnlyList<PhotoDto> Photos);

/// <summary>Lecture des projets pour l'espace admin (jamais mise en cache : le bureau voit toujours la base).</summary>
public interface IProjetAdminReader
{
    /// <summary>Tous les projets, les plus récemment créés d'abord.</summary>
    Task<IReadOnlyList<ProjetAdminResume>> ListerTousAsync(CancellationToken annulation);

    Task<ProjetAdmin?> TrouverAsync(Guid id, CancellationToken annulation);
}

/// <summary>Cas d'usage admin : le tableau des projets et le formulaire d'un projet.</summary>
public sealed class ConsulterProjetsAdmin(IProjetAdminReader lecture)
{
    public Task<IReadOnlyList<ProjetAdminResume>> ListerAsync(CancellationToken annulation) =>
        lecture.ListerTousAsync(annulation);

    public async Task<Resultat<ProjetAdmin>> DetailAsync(Guid id, CancellationToken annulation) =>
        await lecture.TrouverAsync(id, annulation) is { } projet
            ? Resultat.Succes(projet)
            : Resultat.Echec<ProjetAdmin>(Erreurs.ProjetIntrouvable);
}

/// <summary>Cas d'usage admin : supprimer un BROUILLON (et ses photos).</summary>
/// <remarks>
/// Un projet déjà publié n'est jamais supprimé : il est archivé. Des visiteurs ont pu le voir ou le partager,
/// et l'archivage reste réversible (« annulation possible », comme le demande le plan).
/// </remarks>
public sealed class SupprimerProjet(IProjetWriter ecriture, IUniteDeTravail uniteDeTravail, IStockagePhotos stockage)
{
    public async Task<Resultat> ExecuterAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } projet)
        {
            return Resultat.Echec(Erreurs.ProjetIntrouvable);
        }

        if (projet.Statut != StatutPublication.Brouillon)
        {
            return Resultat.Echec(Erreur.Validation(
                "Seul un brouillon peut être supprimé. Un projet déjà publié s'archive : il disparaît du site sans être perdu."));
        }

        Uri[] photos = [.. projet.Photos.Select(p => p.Url)];
        ecriture.Supprimer(projet);
        await uniteDeTravail.EnregistrerAsync(annulation);

        foreach (Uri photo in photos)
        {
            await stockage.SupprimerAsync(photo, CancellationToken.None);
        }

        return Resultat.Succes();
    }
}