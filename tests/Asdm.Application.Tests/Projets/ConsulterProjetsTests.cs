using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Projets;

using Microsoft.Extensions.Caching.Hybrid;

namespace Asdm.Application.Tests.Projets;

public class ConsulterProjetsTests
{
    private readonly IProjetReader _lecture = Substitute.For<IProjetReader>();
    private readonly HybridCache _cache = Donnees.CacheVide();

    private ConsulterProjets CasUsage() => new(_lecture, _cache);

    private static ProjetDetail UneFiche(string titre) =>
        new(Guid.NewGuid(), "puits", titre, "Résumé.", "Description.", DomaineProjet.EauEtAssainissement, [], Donnees.Maintenant);

    [Fact]
    public async Task Refuse_une_page_trop_grande_sans_interroger_la_base()
    {
        Resultat<Page<ProjetResume>> resultat = await CasUsage().ListerAsync(1, 500, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        await _lecture.DidNotReceiveWithAnyArgs().ListerPubliesAsync(default, default, default);
    }

    [Fact]
    public async Task Renvoie_la_page_lue()
    {
        _lecture.ListerPubliesAsync(1, 10, Arg.Any<CancellationToken>()).Returns(new Page<ProjetResume>([], 1, 10, 7));

        Resultat<Page<ProjetResume>> resultat = await CasUsage().ListerAsync(1, 10, CancellationToken.None);

        Assert.Equal(7, resultat.Valeur?.Total);
    }

    [Fact]
    public async Task Une_fiche_inconnue_ou_non_publiee_est_introuvable()
    {
        Resultat<ProjetDetail> resultat = await CasUsage().DetailAsync("brouillon-secret", CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
    }

    [Fact]
    public async Task La_base_n_est_lue_qu_une_fois_pour_la_meme_page()
    {
        _lecture.ListerPubliesAsync(1, 10, Arg.Any<CancellationToken>()).Returns(new Page<ProjetResume>([], 1, 10, 0));

        await CasUsage().ListerAsync(1, 10, CancellationToken.None);
        await CasUsage().ListerAsync(1, 10, CancellationToken.None); // un autre visiteur, une autre requête
        await CasUsage().ListerAsync(2, 10, CancellationToken.None); // une autre page : une autre entrée

        await _lecture.Received(1).ListerPubliesAsync(1, 10, Arg.Any<CancellationToken>());
        await _lecture.Received(1).ListerPubliesAsync(2, 10, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Apres_effacement_de_l_etiquette_projets_la_fiche_est_relue()
    {
        _lecture.TrouverPublieParSlugAsync("puits", Arg.Any<CancellationToken>())
            .Returns(UneFiche("Ancien titre"), UneFiche("Nouveau titre"));

        Resultat<ProjetDetail> avant = await CasUsage().DetailAsync("puits", CancellationToken.None);
        await _cache.RemoveByTagAsync(CachePublic.TagProjets); // ce que fait l'Infrastructure après une modification
        Resultat<ProjetDetail> apres = await CasUsage().DetailAsync("puits", CancellationToken.None);

        Assert.Equal("Ancien titre", avant.Valeur?.Titre);
        Assert.Equal("Nouveau titre", apres.Valeur?.Titre);
    }

    [Theory]
    [InlineData("Puits-D-Eau")]
    [InlineData("puits d'eau")]
    [InlineData("")]
    public async Task Une_adresse_impossible_ne_va_ni_en_base_ni_dans_le_cache(string slug)
    {
        Resultat<ProjetDetail> resultat = await CasUsage().DetailAsync(slug, CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
        await _lecture.DidNotReceiveWithAnyArgs().TrouverPublieParSlugAsync(default!, default);
    }

    [Fact]
    public async Task Une_adresse_trop_longue_est_introuvable_sans_interroger_la_base()
    {
        Resultat<ProjetDetail> resultat = await CasUsage().DetailAsync(new string('a', 81), CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
        await _lecture.DidNotReceiveWithAnyArgs().TrouverPublieParSlugAsync(default!, default);
    }
}