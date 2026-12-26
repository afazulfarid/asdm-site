using Asdm.Application.Actualites;
using Asdm.Application.Campagnes;
using Asdm.Application.Contact;
using Asdm.Application.Projets;
using Asdm.Domain.Commun;

namespace Asdm.Application.TableauDeBord;

/// <summary>Ce qui mérite l'attention du bureau, du plus urgent au moins urgent.</summary>
public enum TypeATraiter
{
    /// <summary>Un projet en ligne sans photo : sa carte s'affiche sans image sur le site.</summary>
    ProjetEnLigneSansPhoto,

    /// <summary>Des campagnes en cours, mais aucune à la une de l'accueil.</summary>
    AucuneCampagneALaUne,

    /// <summary>Un projet commencé mais jamais mis en ligne.</summary>
    ProjetBrouillon,

    /// <summary>Une actualité écrite mais jamais mise en ligne.</summary>
    ActualiteBrouillon,
}

/// <summary>Un point à traiter. <paramref name="Id"/> et <paramref name="Titre"/> désignent le contenu concerné, s'il y en a un.</summary>
public sealed record PointATraiter(TypeATraiter Type, Guid? Id, string? Titre);

/// <summary>Les chiffres et la liste de travail affichés à l'accueil de l'espace admin.</summary>
public sealed record TableauDeBordDto(
    int MessagesNonLus,
    IReadOnlyList<MessageContactDto> DerniersMessages,
    int ProjetsEnLigne,
    int ProjetsBrouillons,
    int ActualitesEnLigne,
    int ActualitesBrouillons,
    int CampagnesEnCours,
    decimal MontantCollecteEnCours,
    IReadOnlyList<PointATraiter> ATraiter);

/// <summary>
/// Cas d'usage admin : l'accueil de l'espace du bureau, en un seul appel.
/// </summary>
/// <remarks>
/// Il réutilise les lectures existantes plutôt que d'ajouter des requêtes SQL sur mesure : pour une association,
/// il y a quelques dizaines de projets au plus, les compter en mémoire est instantané.
/// La règle « qu'est-ce qui est à traiter ? » est ici, en C# testable, et pas dispersée dans les pages Blazor.
/// </remarks>
public sealed class ConsulterTableauDeBord(
    IProjetAdminReader projets,
    IActualiteAdminReader actualites,
    ICampagneAdminReader campagnes,
    IMessageContactReader messages)
{
    public const int NombreDerniersMessages = 3;

    public async Task<TableauDeBordDto> ExecuterAsync(CancellationToken annulation)
    {
        // Les lectures se suivent : elles partagent le même DbContext, qui ne fait qu'une requête à la fois.
        IReadOnlyList<ProjetAdminResume> tousProjets = await projets.ListerTousAsync(annulation);
        IReadOnlyList<ActualiteAdminResume> toutesActualites = await actualites.ListerToutesAsync(annulation);
        IReadOnlyList<CampagneAdmin> toutesCampagnes = await campagnes.ListerToutesAsync(annulation);
        int nonLus = await messages.CompterNonLusAsync(annulation);
        IReadOnlyList<MessageContactDto> derniers = (await messages.ListerAsync(1, NombreDerniersMessages, annulation)).Elements;

        List<CampagneAdmin> enCours = [.. toutesCampagnes.Where(c => !c.EstCloturee)];

        List<PointATraiter> aTraiter =
        [
            .. tousProjets
                .Where(p => p.Statut == StatutPublication.Publie && p.NombrePhotos == 0)
                .Select(p => new PointATraiter(TypeATraiter.ProjetEnLigneSansPhoto, p.Id, p.Titre)),
            .. enCours.Count > 0 && !enCours.Any(c => c.EstMiseEnAvant)
                ? [new PointATraiter(TypeATraiter.AucuneCampagneALaUne, null, null)]
                : Array.Empty<PointATraiter>(),
            .. tousProjets
                .Where(p => p.Statut == StatutPublication.Brouillon)
                .Select(p => new PointATraiter(TypeATraiter.ProjetBrouillon, p.Id, p.Titre)),
            .. toutesActualites
                .Where(a => a.Statut == StatutPublication.Brouillon)
                .Select(a => new PointATraiter(TypeATraiter.ActualiteBrouillon, a.Id, a.Titre)),
        ];

        return new TableauDeBordDto(
            MessagesNonLus: nonLus,
            DerniersMessages: derniers,
            ProjetsEnLigne: tousProjets.Count(p => p.Statut == StatutPublication.Publie),
            ProjetsBrouillons: tousProjets.Count(p => p.Statut == StatutPublication.Brouillon),
            ActualitesEnLigne: toutesActualites.Count(a => a.Statut == StatutPublication.Publie),
            ActualitesBrouillons: toutesActualites.Count(a => a.Statut == StatutPublication.Brouillon),
            CampagnesEnCours: enCours.Count,
            MontantCollecteEnCours: enCours.Sum(c => c.MontantCollecte),
            ATraiter: aTraiter);
    }
}

/// <summary>Cas d'usage admin : le nombre de messages non lus, pour le badge du menu.</summary>
public sealed class CompterMessagesNonLus(IMessageContactReader messages)
{
    public Task<int> ExecuterAsync(CancellationToken annulation) => messages.CompterNonLusAsync(annulation);
}