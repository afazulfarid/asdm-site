using Asdm.Application.Campagnes;
using Asdm.Application.Commun;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Tests.Campagnes;

public class ConsulterCampagnesTests
{
    private readonly ICampagneReader _lecture = Substitute.For<ICampagneReader>();
    private readonly HybridCache _cache = Donnees.CacheVide();

    [Fact]
    public async Task Les_campagnes_sont_lues_une_fois_puis_relues_apres_une_modification()
    {
        _lecture.ListerActivesAsync(Arg.Any<CancellationToken>()).Returns([]);
        ConsulterCampagnes casUsage = new(_lecture, _cache);

        await casUsage.ListerActivesAsync(CancellationToken.None);
        await casUsage.ListerActivesAsync(CancellationToken.None);
        await _cache.RemoveByTagAsync(CachePublic.TagCampagnes);
        await casUsage.ListerActivesAsync(CancellationToken.None);

        await _lecture.Received(2).ListerActivesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Effacer_les_projets_ne_touche_pas_aux_campagnes()
    {
        _lecture.ListerActivesAsync(Arg.Any<CancellationToken>()).Returns([]);
        ConsulterCampagnes casUsage = new(_lecture, _cache);

        await casUsage.ListerActivesAsync(CancellationToken.None);
        await _cache.RemoveByTagAsync(CachePublic.TagProjets);
        await casUsage.ListerActivesAsync(CancellationToken.None);

        await _lecture.Received(1).ListerActivesAsync(Arg.Any<CancellationToken>());
    }
}