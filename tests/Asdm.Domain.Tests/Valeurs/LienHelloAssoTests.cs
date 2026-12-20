using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Tests.Valeurs;

public class LienHelloAssoTests
{
    [Theory]
    [InlineData("https://www.helloasso.com/associations/asdm/formulaires/1")]
    [InlineData("https://helloasso.com/associations/asdm")]
    [InlineData("https://www.helloasso-sandbox.com/associations/asdm-test")]
    public void Accepte_un_lien_https_de_helloasso(string lien)
    {
        Assert.Equal(new Uri(lien), LienHelloAsso.Creer(lien).Url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("pas une adresse")]
    [InlineData("/associations/asdm")]
    [InlineData("http://www.helloasso.com/associations/asdm")]       // pas chiffré
    [InlineData("https://www.paypal.com/asdm")]                       // autre service de paiement
    [InlineData("https://fauxhelloasso.com/asdm")]                    // domaine qui ressemble
    [InlineData("https://www.helloasso.com.pirate.fr/asdm")]          // sous-domaine d'un autre site
    [InlineData("javascript:alert(1)")]                               // tentative d'injection
    public void Refuse_tout_autre_lien(string? lien)
    {
        Assert.Throws<DomaineException>(() => LienHelloAsso.Creer(lien));
    }
}