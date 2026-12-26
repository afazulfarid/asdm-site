using Asdm.Domain.Actualites;
using Asdm.Domain.Evenements;
using Asdm.Domain.Partenaires;
using Asdm.Infrastructure.Persistance;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Persistance;

/// <summary>
/// Actualités, événements et partenaires n'ont pas encore de cas d'usage (modules 6 et 7),
/// mais leurs tables existent déjà : on vérifie ici qu'ils s'enregistrent et se relisent correctement.
/// </summary>
[Collection(CollectionPersistance.Nom)]
public class AutresEntitesTests(BaseDeTest bd)
{
    private static readonly DateTimeOffset Debut = new(2027, 6, 12, 19, 0, 0, TimeSpan.FromHours(2));

    private async Task<T> EnregistrerPuisRelire<T>(T entite, Guid id)
        where T : class
    {
        await bd.DansUnScopeAsync(async sp =>
        {
            AsdmDbContext db = sp.GetRequiredService<AsdmDbContext>();
            db.Add(entite);
            await db.SaveChangesAsync();
        });

        return await bd.DansUnScopeAsync(async sp =>
            await sp.GetRequiredService<AsdmDbContext>().Set<T>().SingleAsync(e => EF.Property<Guid>(e, "Id") == id));
    }

    [Fact]
    public async Task Un_evenement_avec_billetterie_est_relu_a_l_identique()
    {
        Evenement evenement = Evenement.Creer(
            "Soirée culturelle comorienne", Debut, Debut.AddHours(4), "Neuilly-sur-Marne", "10 €", "Musique et cuisine.",
            "https://www.helloasso.com/associations/asdm/evenements/soiree");

        Evenement relu = await EnregistrerPuisRelire(evenement, evenement.Id);

        Assert.Equal(Debut, relu.Debut);
        Assert.Equal(Debut.AddHours(4), relu.Fin);
        Assert.Equal("10 €", relu.Tarif);
        Assert.NotNull(relu.LienInscription);
    }

    [Fact]
    public async Task Un_evenement_sans_billetterie_est_relu_sans_lien()
    {
        Evenement evenement = Evenement.Creer("Pique-nique", Debut, null, "Parc", "Gratuit", "Ouvert à tous.", null);

        Evenement relu = await EnregistrerPuisRelire(evenement, evenement.Id);

        Assert.Null(relu.LienInscription);
        Assert.Null(relu.Fin);
    }

    [Fact]
    public async Task Une_actualite_publiee_est_relue_avec_son_statut()
    {
        Actualite actualite = Actualite.Creer("Le puits est terminé", "Bonne nouvelle pour le quartier.");
        actualite.Publier(Debut);

        Actualite relue = await EnregistrerPuisRelire(actualite, actualite.Id);

        Assert.True(relue.EstVisibleDuPublic);
        Assert.Equal(Debut, relue.PublieLe);
        Assert.Equal("le-puits-est-termine", relue.Slug.Valeur);
    }

    [Fact]
    public async Task Un_partenaire_est_relu_a_l_identique()
    {
        Partenaire partenaire = Partenaire.Creer(
            "Mairie de Neuilly-sur-Marne", new Uri("https://images.exemple.fr/logo.png"), new Uri("https://www.exemple.fr"), 2);

        Partenaire relu = await EnregistrerPuisRelire(partenaire, partenaire.Id);

        Assert.Equal(2, relu.Ordre);
        Assert.Equal(new Uri("https://www.exemple.fr"), relu.SiteWeb);
    }
}