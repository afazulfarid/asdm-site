using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Tests.Valeurs;

public class EmailTests
{
    [Theory]
    [InlineData("prenom.nom@exemple.fr")]
    [InlineData("contact@asdm-monimoimdji.fr")]
    [InlineData("a+b@sous.domaine.com")]
    public void Accepte_une_adresse_bien_formee(string adresse)
    {
        Assert.Equal(adresse, Email.Creer(adresse).Valeur);
    }

    [Fact]
    public void Retire_les_espaces_autour()
    {
        Assert.Equal("a@b.fr", Email.Creer("  a@b.fr ").Valeur);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sans-arobase.fr")]
    [InlineData("@exemple.fr")]
    [InlineData("deux@@exemple.fr")]
    [InlineData("a@b@exemple.fr")]
    [InlineData("nom@sanspoint")]
    [InlineData("nom@.exemple.fr")]
    [InlineData("nom@exemple.fr.")]
    [InlineData("pre nom@exemple.fr")]
    public void Refuse_une_adresse_mal_formee(string? adresse)
    {
        Assert.Throws<DomaineException>(() => Email.Creer(adresse));
    }

    [Fact]
    public void Deux_emails_de_meme_valeur_sont_egaux()
    {
        // Objet-valeur : l'égalité porte sur la valeur, pas sur l'identité.
        Assert.Equal(Email.Creer("a@b.fr"), Email.Creer("a@b.fr"));
    }
}