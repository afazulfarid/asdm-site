using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Tests.Valeurs;

public class SlugTests
{
    [Theory]
    [InlineData("Puits d'eau à Fomboni", "puits-d-eau-a-fomboni")]
    [InlineData("  Rentrée scolaire 2027 !  ", "rentree-scolaire-2027")]
    [InlineData("Œuvres & Cœur", "oeuvres-coeur")]
    [InlineData("Santé -- Éducation", "sante-education")]
    public void Transforme_le_titre_en_adresse_lisible(string titre, string attendu)
    {
        Assert.Equal(attendu, Slug.DepuisTitre(titre).Valeur);
    }

    [Fact]
    public void Coupe_un_titre_trop_long_sans_tiret_final()
    {
        string slug = Slug.DepuisTitre(string.Join(' ', Enumerable.Repeat("projet", 30))).Valeur;

        Assert.True(slug.Length <= Slug.LongueurMax);
        Assert.False(slug.EndsWith('-'));
    }

    [Theory]
    [InlineData("")]
    [InlineData("!!! ???")]
    public void Refuse_un_titre_sans_lettre_ni_chiffre(string titre)
    {
        Assert.Throws<DomaineException>(() => Slug.DepuisTitre(titre));
    }
}