using Asdm.Application.Actualites;
using Asdm.Application.Commun;

namespace Asdm.Application.Tests.Actualites;

public class ConsulterActualitesTests
{
    private readonly IActualiteReader _lecture = Substitute.For<IActualiteReader>();

    private ConsulterActualites CasUsage() => new(_lecture, Donnees.CacheVide());

    [Fact]
    public async Task Refuse_une_page_zero()
    {
        Resultat<Page<ActualiteResume>> resultat = await CasUsage().ListerAsync(0, 10, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
    }

    [Fact]
    public async Task Renvoie_l_actualite_publiee()
    {
        ActualiteDetail actualite = new(Guid.NewGuid(), "le-puits-est-fini", "Le puits est fini", "Texte.", Donnees.Maintenant);
        _lecture.TrouverPublieeParSlugAsync("le-puits-est-fini", Arg.Any<CancellationToken>()).Returns(actualite);

        Resultat<ActualiteDetail> resultat = await CasUsage().DetailAsync("le-puits-est-fini", CancellationToken.None);

        Assert.Equal("Le puits est fini", resultat.Valeur?.Titre);
    }

    [Fact]
    public async Task Une_actualite_inconnue_est_introuvable()
    {
        Resultat<ActualiteDetail> resultat = await CasUsage().DetailAsync("inconnue", CancellationToken.None);

        Assert.Equal(TypeErreur.Introuvable, resultat.Erreur?.Type);
    }
}

public class ExtraitTests
{
    [Fact]
    public void Un_texte_court_est_garde_tel_quel_sur_une_ligne()
    {
        Assert.Equal("Bonne nouvelle. Le puits est fini.", Extrait.Depuis("Bonne nouvelle.\n\nLe puits   est fini."));
    }

    [Fact]
    public void Un_texte_long_est_coupe_a_la_fin_d_un_mot()
    {
        string texte = string.Join(' ', Enumerable.Repeat("solidarité", 40));

        string extrait = Extrait.Depuis(texte);

        Assert.True(extrait.Length <= Extrait.LongueurMax + 1);
        Assert.EndsWith("solidarité…", extrait, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_mot_geant_est_coupe_net()
    {
        string extrait = Extrait.Depuis(new string('a', 500));

        Assert.Equal(Extrait.LongueurMax + 1, extrait.Length);
    }
}