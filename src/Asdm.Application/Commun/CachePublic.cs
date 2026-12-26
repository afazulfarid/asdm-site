using Asdm.Domain.Valeurs;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Commun;

/// <summary>
/// Le cache des pages publiques : une liste de projets lue une fois en base est gardée en mémoire,
/// les visiteurs suivants la reçoivent sans requête SQL.
/// </summary>
/// <remarks>
/// <para>
/// Chaque entrée porte une ÉTIQUETTE (tag) : « projets », « actualites »… Quand le bureau modifie un projet,
/// l'Infrastructure efface d'un coup toutes les entrées étiquetées « projets » (listes et fiches) :
/// le visiteur suivant relit la base et voit la modification tout de suite.
/// </para>
/// <para>
/// <see cref="HybridCache"/> est l'abstraction de cache de .NET : la couche Application l'utilise
/// sans savoir où les données sont rangées (mémoire du serveur aujourd'hui, Redis un jour si besoin).
/// Il évite aussi « l'effet de foule » : si 50 visiteurs arrivent en même temps sur une entrée vide,
/// une seule requête part vers la base, les 49 autres attendent son résultat.
/// </para>
/// </remarks>
public static class CachePublic
{
    public const string TagProjets = "projets";
    public const string TagActualites = "actualites";
    public const string TagCampagnes = "campagnes";

    /// <summary>
    /// Filet de sécurité : même sans modification, une entrée est relue en base au bout de 10 minutes
    /// (par exemple si une modification avait été faite directement en SQL, sans passer par l'API).
    /// </summary>
    public static readonly HybridCacheEntryOptions Options = new()
    {
        Expiration = TimeSpan.FromMinutes(10),
        LocalCacheExpiration = TimeSpan.FromMinutes(10),
    };

    /// <summary>
    /// Une adresse qui ne peut pas exister (trop longue, majuscules, espaces…) est refusée AVANT le cache :
    /// sinon n'importe qui pourrait remplir la mémoire du serveur en demandant des milliers d'adresses inventées.
    /// </summary>
    public static bool EstUneAdressePossible(string slug) =>
        slug.Length is > 0 and <= Slug.LongueurMax
        && slug.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
}