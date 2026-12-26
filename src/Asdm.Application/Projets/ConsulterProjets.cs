using Asdm.Application.Commun;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Projets;

/// <summary>Cas d'usage public : parcourir les projets publiés et ouvrir une fiche.</summary>
/// <remarks>Les résultats passent par le cache (<see cref="CachePublic"/>) : la base n'est lue qu'au premier visiteur.</remarks>
public sealed class ConsulterProjets(IProjetReader lecture, HybridCache cache)
{
    private static readonly string[] Tags = [CachePublic.TagProjets];

    public async Task<Resultat<Page<ProjetResume>>> ListerAsync(int numero, int taille, CancellationToken annulation)
    {
        if (Pagination.Verifier(numero, taille) is { } erreur)
        {
            return Resultat.Echec<Page<ProjetResume>>(erreur);
        }

        // La clé décrit exactement la question posée : la page 2 de 12 projets n'est pas la page 1.
        Page<ProjetResume> page = await cache.GetOrCreateAsync(
            $"projets:page:{numero}:{taille}",
            async a => await lecture.ListerPubliesAsync(numero, taille, a),
            CachePublic.Options,
            Tags,
            annulation);

        return Resultat.Succes(page);
    }

    public async Task<Resultat<ProjetDetail>> DetailAsync(string slug, CancellationToken annulation)
    {
        ProjetDetail? projet = CachePublic.EstUneAdressePossible(slug)
            ? await cache.GetOrCreateAsync(
                $"projets:fiche:{slug}",
                async a => await lecture.TrouverPublieParSlugAsync(slug, a),
                CachePublic.Options,
                Tags,
                annulation)
            : null;

        // Un brouillon renvoie aussi « introuvable » : on ne révèle pas qu'il existe.
        return projet is null
            ? Resultat.Echec<ProjetDetail>(Erreurs.ProjetIntrouvable)
            : Resultat.Succes(projet);
    }
}