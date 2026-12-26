using Asdm.Application.Abstractions;
using Asdm.Application.Campagnes;
using Asdm.Application.Commun;
using Asdm.Application.Contact;
using Asdm.Domain.Campagnes;
using Asdm.Domain.Contact;
using Asdm.Domain.Valeurs;

using Microsoft.Extensions.DependencyInjection;

namespace Asdm.Api.IntegrationTests.Persistance;

[Collection(CollectionPersistance.Nom)]
public class CampagneEtContactDepotTests(BaseDeTest bd)
{
    private static readonly DateTimeOffset Maintenant = new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Une_campagne_et_son_compteur_sont_relus_a_l_identique()
    {
        Campagne campagne = Campagne.Creer(
            TypeCampagne.CagnotteProjet, "Cagnotte du puits", "Pour financer le puits.",
            "https://www.helloasso.com/associations/asdm/collectes/puits", objectifEnEuros: 3000);
        campagne.MettreAJourCompteur(Montant.EnEuros(1234.56m), 42, Maintenant);

        await bd.DansUnScopeAsync(async sp =>
        {
            sp.GetRequiredService<ICampagneWriter>().Ajouter(campagne);
            await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
        });

        Campagne? relue = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<ICampagneWriter>().TrouverAsync(campagne.Id, CancellationToken.None));

        Assert.NotNull(relue);
        Assert.Equal(3000m, relue.Objectif?.Euros);
        Assert.Equal(1234.56m, relue.Compteur.MontantCollecte.Euros);
        Assert.Equal(42, relue.Compteur.Participants);
        Assert.Equal(Maintenant, relue.Compteur.MisAJourLe);
        Assert.Equal(new Uri("https://www.helloasso.com/associations/asdm/collectes/puits"), relue.Lien.Url);
        Assert.Equal(41, relue.Pourcentage);
    }

    [Fact]
    public async Task Les_campagnes_cloturees_ne_sont_pas_affichees_et_la_une_passe_en_premier()
    {
        Campagne aLaUne = Campagne.Creer(TypeCampagne.Don, "ZZ à la une", "Description.", "https://www.helloasso.com/a", null);
        aLaUne.MettreEnAvant();
        Campagne cloturee = Campagne.Creer(TypeCampagne.Don, "AA clôturée", "Description.", "https://www.helloasso.com/b", null);
        cloturee.Cloturer();

        await bd.DansUnScopeAsync(async sp =>
        {
            sp.GetRequiredService<ICampagneWriter>().Ajouter(aLaUne);
            sp.GetRequiredService<ICampagneWriter>().Ajouter(cloturee);
            await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
        });

        IReadOnlyList<CampagneDto> actives = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<ICampagneReader>().ListerActivesAsync(CancellationToken.None));

        Assert.Equal(aLaUne.Id, actives[0].Id);
        Assert.DoesNotContain(actives, c => c.Id == cloturee.Id);
        Assert.Null(actives[0].Objectif); // objectif facultatif : relu comme « aucun »
    }

    [Fact]
    public async Task Un_message_de_contact_est_relu_puis_supprime_quand_il_expire()
    {
        MessageContact vieux = MessageContact.Recevoir(
            "Ali", "ali@exemple.fr", SujetContact.Benevolat, "Je voudrais aider l'association.", Maintenant.AddDays(-400));

        await bd.DansUnScopeAsync(async sp =>
        {
            sp.GetRequiredService<IMessageContactWriter>().Ajouter(vieux);
            await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
        });

        Page<MessageContactDto> page = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IMessageContactReader>().ListerAsync(1, 50, CancellationToken.None));
        MessageContactDto lu = Assert.Single(page.Elements, m => m.Id == vieux.Id);
        Assert.Equal("ali@exemple.fr", lu.Email);
        Assert.Equal(SujetContact.Benevolat, lu.Sujet);

        await bd.DansUnScopeAsync(async sp =>
        {
            IMessageContactWriter ecriture = sp.GetRequiredService<IMessageContactWriter>();
            IReadOnlyList<MessageContact> expires = await ecriture.ListerRecusAvantAsync(Maintenant.AddDays(-365), CancellationToken.None);
            foreach (MessageContact message in expires)
            {
                ecriture.Supprimer(message);
            }

            await sp.GetRequiredService<IUniteDeTravail>().EnregistrerAsync(CancellationToken.None);
        });

        MessageContact? apres = await bd.DansUnScopeAsync(sp =>
            sp.GetRequiredService<IMessageContactWriter>().TrouverAsync(vieux.Id, CancellationToken.None));
        Assert.Null(apres);
    }
}