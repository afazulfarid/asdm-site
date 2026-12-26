using Asdm.Application.Abstractions;
using Asdm.Application.Commun;
using Asdm.Application.Projets;
using Asdm.Domain.Projets;
using Asdm.Domain.Valeurs;

using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Persistance;

[Collection(CollectionPersistance.Nom)]
public class ProjetDepotTests(BaseDeTest bd)
{
    private static readonly DateTimeOffset Maintenant = new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);

    // Chaque test crée ses propres projets (titre unique) : les tests ne se gênent pas entre eux.
    private static Projet NouveauProjet(string titre) =>
        Projet.Creer(titre, "Résumé.", "Description complète.", DomaineProjet.Education);

    private Task Enregistrer(Projet projet) => bd.DansUnScopeAsync(async sp =>
    {
        sp.GetRequiredService<IProjetWriter>().Ajouter(projet);
        await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
    });

    [Fact]
    public async Task Un_projet_et_ses_photos_sont_relus_a_l_identique_et_dans_l_ordre()
    {
        Projet projet = NouveauProjet("École de Mdjoiezi");
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/1.jpg"), "Première");
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/2.jpg"), "Deuxième");
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/3.jpg"), "Troisième");
        projet.DeplacerPhoto(projet.Photos[2].Id, 0); // la troisième devient la photo principale
        await Enregistrer(projet);

        Projet? relu = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IProjetWriter>().TrouverAsync(projet.Id, CancellationToken.None));

        Assert.NotNull(relu);
        Assert.Equal("ecole-de-mdjoiezi", relu.Slug.Valeur);
        Assert.Equal(DomaineProjet.Education, relu.Domaine);
        Assert.Equal(["Troisième", "Première", "Deuxième"], relu.Photos.Select(p => p.TexteAlternatif));
    }

    [Fact]
    public async Task Retirer_une_photo_la_supprime_de_la_base()
    {
        Projet projet = NouveauProjet("Bibliothèque de Fomboni");
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/a.jpg"), "A");
        projet.AjouterPhoto(new Uri("https://images.exemple.fr/b.jpg"), "B");
        await Enregistrer(projet);

        await bd.DansUnScopeAsync(async sp =>
        {
            Projet charge = (await sp.GetRequiredService<IProjetWriter>().TrouverAsync(projet.Id, CancellationToken.None))!;
            charge.RetirerPhoto(charge.Photos[0].Id);
            await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
        });

        Projet? relu = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IProjetWriter>().TrouverAsync(projet.Id, CancellationToken.None));
        Assert.Equal(["B"], relu!.Photos.Select(p => p.TexteAlternatif));
    }

    [Fact]
    public async Task Le_site_public_ne_voit_que_les_projets_publies()
    {
        Projet brouillon = NouveauProjet("Projet encore secret");
        Projet publie = NouveauProjet("Centre de santé de Fomboni");
        publie.AjouterPhoto(new Uri("https://images.exemple.fr/sante.jpg"), "Le centre");
        publie.Publier(Maintenant);
        await Enregistrer(brouillon);
        await Enregistrer(publie);

        (ProjetDetail? fiche, ProjetDetail? secret, Page<ProjetResume> page) = await bd.DansUnScopeAsync(async sp =>
        {
            IProjetReader lecture = sp.GetRequiredService<IProjetReader>();
            return (
                await lecture.TrouverPublieParSlugAsync("centre-de-sante-de-fomboni", CancellationToken.None),
                await lecture.TrouverPublieParSlugAsync("projet-encore-secret", CancellationToken.None),
                await lecture.ListerPubliesAsync(1, 50, CancellationToken.None));
        });

        Assert.Equal("Le centre", fiche?.Photos.Single().TexteAlternatif);
        Assert.Null(secret);
        Assert.Contains(page.Elements, p => p.Id == publie.Id && p.PhotoPrincipale?.TexteAlternatif == "Le centre");
        Assert.DoesNotContain(page.Elements, p => p.Id == brouillon.Id);
    }

    [Fact]
    public async Task Detecte_une_adresse_deja_utilisee_sauf_par_le_projet_lui_meme()
    {
        Projet projet = NouveauProjet("Puits du quartier Bandar Salama");
        await Enregistrer(projet);
        Slug slug = Slug.DepuisTitre("Puits du quartier Bandar Salama");

        (bool pourUnAutre, bool pourLuiMeme) = await bd.DansUnScopeAsync(async sp =>
        {
            IProjetReader lecture = sp.GetRequiredService<IProjetReader>();
            return (
                await lecture.SlugExisteAsync(slug, null, CancellationToken.None),
                await lecture.SlugExisteAsync(slug, projet.Id, CancellationToken.None));
        });

        Assert.True(pourUnAutre);
        Assert.False(pourLuiMeme);
    }

    [Fact]
    public async Task Une_adresse_tapee_avec_des_majuscules_ne_trouve_rien()
    {
        ProjetDetail? fiche = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IProjetReader>().TrouverPublieParSlugAsync("Centre-De-Sante", CancellationToken.None));

        Assert.Null(fiche);
    }
}