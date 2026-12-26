using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Campagnes;

/// <summary>
/// Objet-valeur : les chiffres d'une campagne à un instant donné, lus chez HelloAsso.
/// RGPD : uniquement des totaux, jamais le nom ni l'e-mail des donateurs.
/// </summary>
/// <param name="MisAJourLe">Instant des chiffres, pour ignorer une information plus ancienne arrivée en retard.</param>
public sealed record CompteurCampagne(Montant MontantCollecte, int Participants, DateTimeOffset? MisAJourLe)
{
    /// <summary>Avant la première lecture chez HelloAsso.</summary>
    public static CompteurCampagne Vide { get; } = new(Montant.Zero, 0, null);
}