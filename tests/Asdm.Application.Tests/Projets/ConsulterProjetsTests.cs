using Asdm.Application.Commun;
using Asdm.Application.Projets;

namespace Asdm.Application.Tests.Projets;

public class ConsulterProjetsTests
{
    private readonly IProjetReader _lecture = Substitute.For<IProjetReader>();

    [Fact]
    public async Task Refuse_une_page_trop_grande_sans_interroger_la_base()
    {
        Resultat<Page<ProjetResume>> resultat = await new ConsulterProjets(_lecture).ListerAsync(1, 500, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        await _lecture.DidNotReceiveWithAnyArgs().ListerPubliesAsync(default, default, default);
    }

    [Fact]
    public async Task Renvoie_la_page_lue()
    {
        Page<ProjetResume> page = new([], 1, 10, 0);
        _lecture.ListerPubliesAsync(1, 10, Arg.Any<CancellationToken>()).Returns(page);

        Resultat<Page<ProjetResume>> resultat = await new ConsulterProjets(_lecture).ListerAsync(1, 10, CancellationToken.None);

        Assert.Same(page, resultat.Valeur);
    }

    [Fact]
    public async Task Une_fiche_inconnue_ou_non_publiee_est_introuvable()
    {
        Resultat<ProjetDetail> resultat = await new ConsulterProjets(_lecture).DetailAsync("brouillon-secret", CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
    }
}