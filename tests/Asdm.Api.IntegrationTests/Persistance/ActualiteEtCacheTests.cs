using Asdm.Application.Actualites;
using Asdm.Application.Commun;
using Asdm.Domain.Actualites;
using Asdm.Domain.Contact;
using Asdm.Domain.Projets;
using Asdm.Infrastructure.Persistance;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Persistance;

[Collection(CollectionPersistance.Nom)]
public class ActualiteEtCacheTests(BaseDeTest bd)
{
    private static readonly DateTimeOffset Maintenant = new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);

    private Task Enregistrer(params object[] entites) => bd.DansUnScopeAsync(async sp =>
    {
        AsdmDbContext db = sp.GetRequiredService<AsdmDbContext>();
        db.AddRange(entites);
        await db.SaveChangesAsync();
    });

    [Fact]
    public async Task Les_actualites_publiees_sont_listees_avec_un_extrait()
    {
        Actualite longue = Actualite.Creer("Retour sur la soirée de juin", string.Join(' ', Enumerable.Repeat("Merci à tous.", 60)));
        longue.Publier(Maintenant);
        Actualite brouillon = Actualite.Creer("Brouillon pas encore relu", "Texte.");
        await Enregistrer(longue, brouillon);

        Page<ActualiteResume> page = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IActualiteReader>().ListerPublieesAsync(1, 50, CancellationToken.None));

        ActualiteResume resume = Assert.Single(page.Elements, a => a.Id == longue.Id);
        Assert.Equal("retour-sur-la-soiree-de-juin", resume.Slug);
        Assert.EndsWith("…", resume.Extrait, StringComparison.Ordinal);
        Assert.True(resume.Extrait.Length <= Extrait.LongueurMax + 1);
        Assert.DoesNotContain(page.Elements, a => a.Id == brouillon.Id);
    }

    [Fact]
    public async Task Une_actualite_publiee_se_lit_par_son_adresse_et_un_brouillon_non()
    {
        Actualite publiee = Actualite.Creer("Le puits du quartier est en service", "Texte complet.\n\nDeuxième paragraphe.");
        publiee.Publier(Maintenant);
        Actualite brouillon = Actualite.Creer("Annonce encore secrète", "Texte.");
        await Enregistrer(publiee, brouillon);

        (ActualiteDetail? trouvee, ActualiteDetail? secrete) = await bd.DansUnScopeAsync(async sp =>
        {
            IActualiteReader lecture = sp.GetRequiredService<IActualiteReader>();
            return (
                await lecture.TrouverPublieeParSlugAsync("le-puits-du-quartier-est-en-service", CancellationToken.None),
                await lecture.TrouverPublieeParSlugAsync("annonce-encore-secrete", CancellationToken.None));
        });

        Assert.Equal("Texte complet.\n\nDeuxième paragraphe.", trouvee?.Contenu);
        Assert.Null(secrete);
    }

    [Fact]
    public async Task Enregistrer_un_projet_vide_le_cache_des_projets_mais_pas_celui_des_campagnes()
    {
        HybridCache cache = await bd.DansUnScopeAsync(sp => Task.FromResult(sp.GetRequiredService<HybridCache>()));
        string cleProjets = $"test:projets:{Guid.NewGuid()}";
        string cleCampagnes = $"test:campagnes:{Guid.NewGuid()}";
        await cache.GetOrCreateAsync(cleProjets, _ => ValueTask.FromResult("avant"), tags: [CachePublic.TagProjets]);
        await cache.GetOrCreateAsync(cleCampagnes, _ => ValueTask.FromResult("avant"), tags: [CachePublic.TagCampagnes]);

        await Enregistrer(Projet.Creer("Projet qui vide le cache", "Résumé.", "Description.", DomaineProjet.Sante));

        Assert.Equal("après", await cache.GetOrCreateAsync(cleProjets, _ => ValueTask.FromResult("après")));
        Assert.Equal("avant", await cache.GetOrCreateAsync(cleCampagnes, _ => ValueTask.FromResult("après")));
    }

    [Fact]
    public async Task Un_message_de_contact_ne_vide_aucun_cache()
    {
        HybridCache cache = await bd.DansUnScopeAsync(sp => Task.FromResult(sp.GetRequiredService<HybridCache>()));
        string cle = $"test:actualites:{Guid.NewGuid()}";
        await cache.GetOrCreateAsync(cle, _ => ValueTask.FromResult("avant"), tags: [CachePublic.TagActualites]);

        await Enregistrer(MessageContact.Recevoir("Ali", "ali@exemple.fr", SujetContact.Information, "Bonjour l'association.", Maintenant));

        Assert.Equal("avant", await cache.GetOrCreateAsync(cle, _ => ValueTask.FromResult("après")));
    }
}