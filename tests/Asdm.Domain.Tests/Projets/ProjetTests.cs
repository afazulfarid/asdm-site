using Asdm.Domain.Commun;
using Asdm.Domain.Projets;

namespace Asdm.Domain.Tests.Projets;

public class ProjetTests
{
    private static readonly Uri UnePhoto = new("https://images.exemple.fr/puits.jpg");

    private static Projet UnProjet() =>
        Projet.Creer("Puits d'eau à Fomboni", "Un puits pour le quartier.", "Description complète.", DomaineProjet.EauEtAssainissement);

    private static Projet UnProjetPublie()
    {
        Projet projet = UnProjet();
        projet.AjouterPhoto(UnePhoto, "Le puits terminé");
        projet.Publier(Dates.Aujourdhui);
        return projet;
    }

    [Fact]
    public void Un_nouveau_projet_est_un_brouillon_avec_son_slug()
    {
        Projet projet = UnProjet();

        Assert.Equal(StatutPublication.Brouillon, projet.Statut);
        Assert.False(projet.EstVisibleDuPublic);
        Assert.Equal("puits-d-eau-a-fomboni", projet.Slug.Valeur);
        Assert.NotEqual(Guid.Empty, projet.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Refuse_un_titre_vide(string? titre)
    {
        DomaineException erreur = Assert.Throws<DomaineException>(
            () => Projet.Creer(titre, "Résumé", "Description", DomaineProjet.Sante));

        Assert.Equal("Le titre est obligatoire.", erreur.Message);
    }

    [Fact]
    public void Refuse_un_titre_trop_long()
    {
        string titre = new('a', Projet.TitreLongueurMax + 1);
        Assert.Throws<DomaineException>(() => Projet.Creer(titre, "Résumé", "Description", DomaineProjet.Sante));
    }

    [Fact]
    public void Refuse_un_domaine_inconnu()
    {
        Assert.Throws<DomaineException>(() => Projet.Creer("Titre", "Résumé", "Description", (DomaineProjet)99));
    }

    [Fact]
    public void Ne_se_publie_pas_sans_photo()
    {
        Projet projet = UnProjet();

        Assert.Throws<DomaineException>(() => projet.Publier(Dates.Aujourdhui));
        Assert.Equal(StatutPublication.Brouillon, projet.Statut);
    }

    [Fact]
    public void Se_publie_avec_une_photo_et_garde_sa_premiere_date_de_publication()
    {
        Projet projet = UnProjetPublie();

        projet.Archiver();
        projet.Publier(Dates.Aujourdhui.AddDays(30));

        Assert.True(projet.EstVisibleDuPublic);
        Assert.Equal(Dates.Aujourdhui, projet.PublieLe);
    }

    [Fact]
    public void Un_brouillon_ne_s_archive_pas()
    {
        Assert.Throws<DomaineException>(() => UnProjet().Archiver());
    }

    [Fact]
    public void Le_slug_suit_le_titre_tant_que_le_projet_est_un_brouillon()
    {
        Projet projet = UnProjet();

        projet.Modifier("École de Fomboni", "Résumé", "Description", DomaineProjet.Education);

        Assert.Equal("ecole-de-fomboni", projet.Slug.Valeur);
    }

    [Fact]
    public void Le_slug_ne_change_plus_apres_publication()
    {
        Projet projet = UnProjetPublie();

        projet.Modifier("Nouveau titre", "Résumé", "Description", DomaineProjet.EauEtAssainissement);

        Assert.Equal("Nouveau titre", projet.Titre);
        Assert.Equal("puits-d-eau-a-fomboni", projet.Slug.Valeur);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        Projet projet = UnProjet();

        Assert.Throws<DomaineException>(
            () => projet.Modifier("Nouveau titre", resume: "", "Description", DomaineProjet.Sante));

        // Tout est validé avant d'écrire : le projet n'est pas à moitié modifié.
        Assert.Equal("Puits d'eau à Fomboni", projet.Titre);
        Assert.Equal(DomaineProjet.EauEtAssainissement, projet.Domaine);
    }

    [Fact]
    public void Refuse_une_photo_sans_description()
    {
        Assert.Throws<DomaineException>(() => UnProjet().AjouterPhoto(UnePhoto, " "));
    }

    [Fact]
    public void Refuse_une_photo_non_https()
    {
        Assert.Throws<DomaineException>(
            () => UnProjet().AjouterPhoto(new Uri("http://images.exemple.fr/puits.jpg"), "Le puits"));
    }

    [Fact]
    public void Refuse_plus_de_20_photos()
    {
        Projet projet = UnProjet();
        for (int i = 0; i < Projet.PhotosMax; i++)
        {
            projet.AjouterPhoto(UnePhoto, $"Photo {i}");
        }

        Assert.Throws<DomaineException>(() => projet.AjouterPhoto(UnePhoto, "Une de trop"));
    }

    [Fact]
    public void Un_projet_publie_garde_au_moins_une_photo()
    {
        Projet projet = UnProjetPublie();

        Assert.Throws<DomaineException>(() => projet.RetirerPhoto(projet.Photos[0].Id));
    }

    [Fact]
    public void Deplace_une_photo_en_premiere_position()
    {
        Projet projet = UnProjet();
        projet.AjouterPhoto(UnePhoto, "Avant");
        Photo apres = projet.AjouterPhoto(UnePhoto, "Après");

        projet.DeplacerPhoto(apres.Id, 0);

        Assert.Equal(["Après", "Avant"], projet.Photos.Select(p => p.TexteAlternatif));
    }

    [Fact]
    public void Refuse_une_photo_d_un_autre_projet()
    {
        Assert.Throws<DomaineException>(() => UnProjet().RetirerPhoto(Guid.NewGuid()));
    }
}