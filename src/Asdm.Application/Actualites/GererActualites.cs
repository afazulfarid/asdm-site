using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Domain.Actualites;
using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Application.Actualites;

/// <summary>Une ligne du tableau des actualités dans l'espace admin.</summary>
public sealed record ActualiteAdminResume(Guid Id, string Slug, string Titre, StatutPublication Statut, DateTimeOffset? PublieLe);

/// <summary>Une actualité complète, pour le formulaire de modification.</summary>
public sealed record ActualiteAdmin(Guid Id, string Slug, string Titre, string Contenu, StatutPublication Statut, DateTimeOffset? PublieLe);

/// <summary>Lecture des actualités pour l'espace admin.</summary>
public interface IActualiteAdminReader
{
    Task<IReadOnlyList<ActualiteAdminResume>> ListerToutesAsync(CancellationToken annulation);

    Task<ActualiteAdmin?> TrouverAsync(Guid id, CancellationToken annulation);

    /// <summary>Vrai si une autre actualité utilise déjà cette adresse.</summary>
    Task<bool> SlugExisteAsync(Slug slug, Guid? saufActualite, CancellationToken annulation);
}

/// <summary>Écriture des actualités (pattern Repository), comme pour les projets.</summary>
public interface IActualiteWriter
{
    Task<Actualite?> TrouverAsync(Guid id, CancellationToken annulation);

    void Ajouter(Actualite actualite);

    void Supprimer(Actualite actualite);
}

public sealed record EcrireActualiteCommande(string? Titre, string? Contenu);

/// <summary>Cas d'usage admin : le tableau des actualités et le formulaire d'une actualité.</summary>
public sealed class ConsulterActualitesAdmin(IActualiteAdminReader lecture)
{
    public Task<IReadOnlyList<ActualiteAdminResume>> ListerAsync(CancellationToken annulation) =>
        lecture.ListerToutesAsync(annulation);

    public async Task<Resultat<ActualiteAdmin>> DetailAsync(Guid id, CancellationToken annulation) =>
        await lecture.TrouverAsync(id, annulation) is { } actualite
            ? Resultat.Succes(actualite)
            : Resultat.Echec<ActualiteAdmin>(Erreurs.ActualiteIntrouvable);
}

/// <summary>Cas d'usage admin : écrire une actualité (en brouillon).</summary>
public sealed class CreerActualite(IActualiteAdminReader lecture, IActualiteWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(EcrireActualiteCommande commande, CancellationToken annulation)
    {
        Resultat<Actualite> creation = Resultat.Capturer(() => Actualite.Creer(commande.Titre, commande.Contenu));
        if (creation.Valeur is not { } actualite)
        {
            return Resultat.Echec<Guid>(creation.Erreur!);
        }

        if (await lecture.SlugExisteAsync(actualite.Slug, null, annulation))
        {
            return Resultat.Echec<Guid>(AdresseDejaPrise(actualite.Slug));
        }

        ecriture.Ajouter(actualite);
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes(actualite.Id);
    }

    internal static Erreur AdresseDejaPrise(Slug slug) =>
        Erreur.Conflit($"Une actualité utilise déjà l'adresse « {slug} ». Choisissez un titre un peu différent.");
}

/// <summary>Cas d'usage admin : corriger une actualité.</summary>
public sealed class ModifierActualite(IActualiteAdminReader lecture, IActualiteWriter ecriture, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat> ExecuterAsync(Guid id, EcrireActualiteCommande commande, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } actualite)
        {
            return Resultat.Echec(Erreurs.ActualiteIntrouvable);
        }

        Resultat modification = Resultat.Capturer(() => actualite.Modifier(commande.Titre, commande.Contenu));
        if (!modification.EstReussi)
        {
            return modification;
        }

        if (await lecture.SlugExisteAsync(actualite.Slug, actualite.Id, annulation))
        {
            return Resultat.Echec(CreerActualite.AdresseDejaPrise(actualite.Slug));
        }

        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }
}

/// <summary>Cas d'usage admin : publier, archiver ou supprimer (brouillon seulement) une actualité.</summary>
public sealed class PublierActualite(IActualiteWriter ecriture, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    public async Task<Resultat> PublierAsync(Guid id, CancellationToken annulation) =>
        await ChangerAsync(id, a => a.Publier(horloge.GetUtcNow()), annulation);

    public async Task<Resultat> ArchiverAsync(Guid id, CancellationToken annulation) =>
        await ChangerAsync(id, a => a.Archiver(), annulation);

    public async Task<Resultat> SupprimerAsync(Guid id, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } actualite)
        {
            return Resultat.Echec(Erreurs.ActualiteIntrouvable);
        }

        if (actualite.Statut != StatutPublication.Brouillon)
        {
            return Resultat.Echec(Erreur.Validation(
                "Seul un brouillon peut être supprimé. Une actualité déjà publiée s'archive : elle disparaît du site sans être perdue."));
        }

        ecriture.Supprimer(actualite);
        await uniteDeTravail.EnregistrerAsync(annulation);
        return Resultat.Succes();
    }

    private async Task<Resultat> ChangerAsync(Guid id, Action<Actualite> changement, CancellationToken annulation)
    {
        if (await ecriture.TrouverAsync(id, annulation) is not { } actualite)
        {
            return Resultat.Echec(Erreurs.ActualiteIntrouvable);
        }

        Resultat resultat = Resultat.Capturer(() => changement(actualite));
        if (resultat.EstReussi)
        {
            await uniteDeTravail.EnregistrerAsync(annulation);
        }

        return resultat;
    }
}