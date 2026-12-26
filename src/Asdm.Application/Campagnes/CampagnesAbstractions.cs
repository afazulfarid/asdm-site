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