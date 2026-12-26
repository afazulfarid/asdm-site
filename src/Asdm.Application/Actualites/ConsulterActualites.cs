using Asdm.Application.Commun;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Actualites;

/// <summary>Cas d'usage public : lire les nouvelles de l'association (page Événements et actualités).</summary>
public sealed class ConsulterActualites(IActualiteReader lecture, HybridCache cache)
{
    private static readonly string[] Tags = [CachePublic.TagActualites];

    public async Task<Resultat<Page<ActualiteResume>>> ListerAsync(int numero, int taille, CancellationToken annulation)
    {
        if (Pagination.Verifier(numero, taille) is { } erreur)
        {
            return Resultat.Echec<Page<ActualiteResume>>(erreur);
        }

        Page<ActualiteResume> page = await cache.GetOrCreateAsync(
            $"actualites:page:{numero}:{taille}",
            async a => await lecture.ListerPublieesAsync(numero, taille, a),
            CachePublic.Options,
            Tags,
            annulation);

        return Resultat.Succes(page);
    }

    public async Task<Resultat<ActualiteDetail>> DetailAsync(string slug, CancellationToken annulation)
    {
        ActualiteDetail? actualite = CachePublic.EstUneAdressePossible(slug)
            ? await cache.GetOrCreateAsync(
                $"actualites:fiche:{slug}",
                async a => await lecture.TrouverPublieeParSlugAsync(slug, a),
                CachePublic.Options,
                Tags,
                annulation)
            : null;

        return actualite is null
            ? Resultat.Echec<ActualiteDetail>(Erreurs.ActualiteIntrouvable)
            : Resultat.Succes(actualite);
    }
}