using Asdm.Application.Commun;
using Asdm.Domain.Commun;

namespace Asdm.Application.Tests.Commun;

public class ResultatTests
{
    [Fact]
    public void Capturer_transforme_une_regle_du_Domaine_en_erreur_de_validation()
    {
        Resultat resultat = Resultat.Capturer(() => throw new DomaineException("Le titre est obligatoire."));

        Assert.False(resultat.EstReussi);
        Assert.Equal(Erreur.Validation("Le titre est obligatoire."), resultat.Erreur);
    }

    [Fact]
    public void Capturer_laisse_passer_les_vraies_pannes()
    {
        // Une panne (bug, base injoignable…) n'est pas une erreur de saisie : elle ne doit pas être cachée.
        Assert.Throws<InvalidOperationException>(() => Resultat.Capturer(() => throw new InvalidOperationException()));
    }

    [Fact]
    public void Capturer_renvoie_la_valeur_en_cas_de_succes()
    {
        Resultat<int> resultat = Resultat.Capturer(() => 42);

        Assert.True(resultat.EstReussi);
        Assert.Equal(42, resultat.Valeur);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public void La_pagination_refuse_des_valeurs_hors_limites(int numero, int taille)
    {
        Assert.Equal(TypeErreur.Validation, Pagination.Verifier(numero, taille)?.Type);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    public void Calcule_le_nombre_de_pages(int total, int pages)
    {
        Page<string> page = new([], Numero: 1, Taille: 10, Total: total);
        Assert.Equal(pages, page.NombreDePages);
    }
}