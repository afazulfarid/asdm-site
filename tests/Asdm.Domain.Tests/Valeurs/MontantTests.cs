using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Tests.Valeurs;

public class MontantTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(12.5)]
    [InlineData(1840.99)]
    public void Accepte_un_montant_positif_au_centime(decimal euros)
    {
        Assert.Equal(euros, Montant.EnEuros(euros).Euros);
    }

    [Fact]
    public void Refuse_un_montant_negatif()
    {
        Assert.Throws<DomaineException>(() => Montant.EnEuros(-1));
    }

    [Fact]
    public void Refuse_plus_de_deux_decimales()
    {
        Assert.Throws<DomaineException>(() => Montant.EnEuros(12.345m));
    }

    [Fact]
    public void Zero_vaut_zero_euro()
    {
        Assert.Equal(0m, Montant.Zero.Euros);
    }

    [Fact]
    public void S_affiche_en_euros_a_la_francaise()
    {
        // « 1 840,00 € » : le séparateur de milliers est une espace insécable fine selon la culture.
        string texte = Montant.EnEuros(1840).ToString();
        Assert.StartsWith("1", texte, StringComparison.Ordinal);
        Assert.EndsWith("840,00 €", texte, StringComparison.Ordinal);
    }
}