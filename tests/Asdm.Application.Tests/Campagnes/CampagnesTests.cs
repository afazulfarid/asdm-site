using Asdm.Application.Abstractions;
using Asdm.Application.Campagnes;
using Asdm.Application.Commun;
using Asdm.Domain.Campagnes;

namespace Asdm.Application.Tests.Campagnes;

public class CampagnesTests
{
    private readonly ICampagneWriter _ecriture = Substitute.For<ICampagneWriter>();
    private readonly IUniteDeTravail _uniteDeTravail = Substitute.For<IUniteDeTravail>();

    private Campagne Existante(Campagne campagne)
    {
        _ecriture.TrouverAsync(campagne.Id, Arg.Any<CancellationToken>()).Returns(campagne);
        return campagne;
    }

    [Fact]
    public async Task Creer_refuse_un_lien_hors_HelloAsso()
    {
        Resultat<Guid> resultat = await new CreerCampagne(_ecriture, _uniteDeTravail).ExecuterAsync(
            new CreerCampagneCommande(TypeCampagne.Don, "Nom", "Description", "https://www.paypal.com/asdm", null),
            CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        _ecriture.DidNotReceiveWithAnyArgs().Ajouter(default!);
    }

    [Fact]
    public async Task Mettre_en_avant_retire_l_ancienne_campagne_de_la_une()
    {
        Campagne ancienne = Donnees.UneCampagne("Ancienne");
        ancienne.MettreEnAvant();
        Campagne nouvelle = Existante(Donnees.UneCampagne("Nouvelle"));
        _ecriture.ListerMisesEnAvantAsync(Arg.Any<CancellationToken>()).Returns([ancienne]);

        Resultat resultat = await new MettreCampagneEnAvant(_ecriture, _uniteDeTravail).ExecuterAsync(nouvelle.Id, CancellationToken.None);

        Assert.True(resultat.EstReussi);
        Assert.True(nouvelle.EstMiseEnAvant);
        Assert.False(ancienne.EstMiseEnAvant);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>()); // un seul enregistrement pour les deux
    }

    [Fact]
    public async Task Remettre_en_avant_la_campagne_deja_a_la_une_ne_la_retire_pas()
    {
        Campagne campagne = Existante(Donnees.UneCampagne());
        campagne.MettreEnAvant();
        _ecriture.ListerMisesEnAvantAsync(Arg.Any<CancellationToken>()).Returns([campagne]);

        await new MettreCampagneEnAvant(_ecriture, _uniteDeTravail).ExecuterAsync(campagne.Id, CancellationToken.None);

        Assert.True(campagne.EstMiseEnAvant);
    }

    [Fact]
    public async Task Une_campagne_cloturee_ne_passe_pas_a_la_une_et_l_ancienne_y_reste()
    {
        Campagne ancienne = Donnees.UneCampagne("Ancienne");
        ancienne.MettreEnAvant();
        Campagne cloturee = Existante(Donnees.UneCampagne("Clôturée"));
        cloturee.Cloturer();
        _ecriture.ListerMisesEnAvantAsync(Arg.Any<CancellationToken>()).Returns([ancienne]);

        Resultat resultat = await new MettreCampagneEnAvant(_ecriture, _uniteDeTravail).ExecuterAsync(cloturee.Id, CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
        Assert.True(ancienne.EstMiseEnAvant);
        await _uniteDeTravail.DidNotReceiveWithAnyArgs().EnregistrerAsync(default);
    }

    [Fact]
    public async Task Le_compteur_n_enregistre_que_s_il_change()
    {
        Campagne campagne = Existante(Donnees.UneCampagne());
        MettreAJourCompteurCampagne casUsage = new(_ecriture, _uniteDeTravail);

        Resultat<bool> premier = await casUsage.ExecuterAsync(
            new MettreAJourCompteurCommande(campagne.Id, 200, 5, Donnees.Maintenant), CancellationToken.None);
        Resultat<bool> enRetard = await casUsage.ExecuterAsync(
            new MettreAJourCompteurCommande(campagne.Id, 100, 3, Donnees.Maintenant.AddMinutes(-5)), CancellationToken.None);

        Assert.True(premier.Valeur);
        Assert.False(enRetard.Valeur);
        Assert.Equal(200m, campagne.Compteur.MontantCollecte.Euros);
        await _uniteDeTravail.Received(1).EnregistrerAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Le_compteur_refuse_un_montant_negatif()
    {
        Campagne campagne = Existante(Donnees.UneCampagne());

        Resultat<bool> resultat = await new MettreAJourCompteurCampagne(_ecriture, _uniteDeTravail).ExecuterAsync(
            new MettreAJourCompteurCommande(campagne.Id, -10, 1, Donnees.Maintenant), CancellationToken.None);

        Assert.Equal(TypeErreur.Validation, resultat.Erreur?.Type);
    }
}