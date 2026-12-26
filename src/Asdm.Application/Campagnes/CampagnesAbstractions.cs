using Asdm.Domain.Campagnes;

namespace Asdm.Application.Campagnes;

/// <summary>Une campagne affichée sur le site, avec son compteur.</summary>
public sealed record CampagneDto(
    Guid Id,
    TypeCampagne Type,
    string Nom,
    string Description,
    Uri Lien,
    decimal? Objectif,
    decimal MontantCollecte,
    int Participants,
    int? Pourcentage,
    bool EstMiseEnAvant);

/// <summary>Lecture publique des campagnes (implémentée au module 5).</summary>
public interface ICampagneReader
{
    /// <summary>Les campagnes non clôturées, celle mise en avant en premier.</summary>
    Task<IReadOnlyList<CampagneDto>> ListerActivesAsync(CancellationToken annulation);
}

/// <summary>Écriture des campagnes, pour l'espace admin et le compteur HelloAsso.</summary>
public interface ICampagneWriter
{
    Task<Campagne?> TrouverAsync(Guid id, CancellationToken annulation);

    Task<IReadOnlyList<Campagne>> ListerMisesEnAvantAsync(CancellationToken annulation);

    void Ajouter(Campagne campagne);
}
/// <summary>Une campagne vue par le bureau, clôturée ou non.</summary>
public sealed record CampagneAdmin(
    Guid Id,
    TypeCampagne Type,
    string Nom,
    string Description,
    Uri Lien,
    decimal? Objectif,
    decimal MontantCollecte,
    int Participants,
    DateTimeOffset? CompteurMisAJourLe,
    bool EstMiseEnAvant,
    bool EstCloturee);

/// <summary>Lecture des campagnes pour l'espace admin.</summary>
public interface ICampagneAdminReader
{
    /// <summary>Toutes les campagnes : en cours d'abord (celle à la une en tête), puis les clôturées.</summary>
    Task<IReadOnlyList<CampagneAdmin>> ListerToutesAsync(CancellationToken annulation);
}