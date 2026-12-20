using Asdm.Domain.Commun;
using Asdm.Domain.Partenaires;

namespace Asdm.Domain.Tests.Partenaires;

public class PartenaireTests
{
    private static readonly Uri Logo = new("https://images.exemple.fr/logo.png");

    [Fact]
    public void Se_cree_sans_site_web()
    {
        Partenaire partenaire = Partenaire.Creer("Mairie de Neuilly-sur-Marne", Logo, siteWeb: null, ordre: 0);

        Assert.Null(partenaire.SiteWeb);
    }

    [Fact]
    public void Refuse_un_ordre_negatif()
    {
        Assert.Throws<DomaineException>(() => Partenaire.Creer("Nom", Logo, null, ordre: -1));
    }

    [Fact]
    public void Refuse_un_logo_non_https()
    {
        Assert.Throws<DomaineException>(
            () => Partenaire.Creer("Nom", new Uri("http://images.exemple.fr/logo.png"), null, 0));
    }

    [Fact]
    public void Deux_entites_avec_le_meme_identifiant_sont_la_meme_entite()
    {
        Partenaire partenaire = Partenaire.Creer("Nom", Logo, null, 0);
        Partenaire autre = Partenaire.Creer("Nom", Logo, null, 0);

        Assert.Equal(partenaire, partenaire);
        Assert.NotEqual(partenaire, autre); // mêmes valeurs, mais deux partenaires différents
    }
}