using Asdm.Client.Models;

namespace Asdm.Client.Api;

// La forme exacte des JSON renvoyés par l'API (le « contrat »).
// Le site ne référence pas les projets du serveur : il décrit lui-même ce qu'il reçoit.
// Si l'API change un nom de champ, c'est ici (et seulement ici) qu'il faut le suivre.

public sealed record PageApi<T>(IReadOnlyList<T> Elements, int Numero, int Taille, int Total, int NombreDePages, bool APageSuivante);

public sealed record PhotoApi(Guid Id, Uri Url, string TexteAlternatif);

public sealed record ProjetResumeApi(
    Guid Id, string Slug, string Titre, string Resume, DomaineProjet Domaine, PhotoApi? PhotoPrincipale, DateTimeOffset? PublieLe);

public sealed record ProjetDetailApi(
    Guid Id, string Slug, string Titre, string Resume, string Description, DomaineProjet Domaine,
    IReadOnlyList<PhotoApi> Photos, DateTimeOffset? PublieLe);

public sealed record ActualiteResumeApi(Guid Id, string Slug, string Titre, string Extrait, DateTimeOffset? PublieLe);

public sealed record ActualiteDetailApi(Guid Id, string Slug, string Titre, string Contenu, DateTimeOffset? PublieLe);

public sealed record CampagneApi(
    Guid Id, TypeCampagne Type, string Nom, string Description, Uri Lien,
    decimal? Objectif, decimal MontantCollecte, int Participants, int? Pourcentage, bool EstMiseEnAvant)
{
    /// <summary>Le modèle d'affichage utilisé par la carte de campagne.</summary>
    public Campagne VersAffichage() =>
        new(Type, Nom, Description, MontantCollecte, Objectif, Participants, Lien.AbsoluteUri, EstMiseEnAvant);
}