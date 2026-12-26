using Asdm.Domain.Projets;

namespace Asdm.Application.Projets;

// DTO (Data Transfer Object) : de simples paquets de données, sans règle métier, envoyés au site.
// On n'envoie jamais les entités elles-mêmes : le site ne doit ni pouvoir les modifier,
// ni dépendre de leur forme interne. Et on choisit précisément ce qui sort (rien de plus).

public sealed record PhotoDto(Guid Id, Uri Url, string TexteAlternatif);

/// <summary>Un projet dans la liste publique.</summary>
public sealed record ProjetResume(
    Guid Id,
    string Slug,
    string Titre,
    string Resume,
    DomaineProjet Domaine,
    PhotoDto? PhotoPrincipale,
    DateTimeOffset? PublieLe);

/// <summary>La fiche complète d'un projet.</summary>
public sealed record ProjetDetail(
    Guid Id,
    string Slug,
    string Titre,
    string Resume,
    string Description,
    DomaineProjet Domaine,
    IReadOnlyList<PhotoDto> Photos,
    DateTimeOffset? PublieLe);