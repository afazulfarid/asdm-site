using Asdm.Domain.Campagnes;
using Asdm.Domain.Commun;
using Asdm.Domain.Valeurs;

namespace Asdm.Domain.Tests.Campagnes;

public class CampagneTests
{
    private const string Lien = "https://www.helloasso.com/associations/asdm/formulaires/1";

    private static Campagne UneCampagne(decimal? objectif = 5000) =>
        Campagne.Creer(TypeCampagne.Don, "Fonds de solidarité", "Pour les projets à Fomboni.", Lien, objectif);

    [Fact]
    public void Une_nouvelle_campagne_a_un_compteur_vide()
    {
        Campagne campagne = UneCampagne();

        Assert.Equal(CompteurCampagne.Vide, campagne.Compteur);
        Assert.Equal(0, campagne.Pourcentage);
    }

    [Fact]
    public void Refuse_un_lien_qui_n_est_pas_helloasso()
    {
        Assert.Throws<DomaineException>(
            () => Campagne.Creer(TypeCampagne.Don, "Nom", "Description", "https://www.paypal.com/asdm", null));
    }

    [Fact]
    public void Refuse_un_objectif_de_zero()
    {
        Assert.Throws<DomaineException>(() => UneCampagne(objectif: 0));
    }

    [Theory]
    [InlineData(1840, 37)]     // 36,8 % arrondi
    [InlineData(5000, 100)]
    [InlineData(7500, 100)]    // objectif dépassé : la barre s'arrête à 100 %
    public void Calcule_la_progression_vers_l_objectif(decimal collecte, int pourcentage)
    {
        Campagne campagne = UneCampagne();

        campagne.MettreAJourCompteur(Montant.EnEuros(collecte), 10, Dates.Aujourdhui);

        Assert.Equal(pourcentage, campagne.Pourcentage);
    }

    [Fact]
    public void Sans_objectif_il_n_y_a_pas_de_pourcentage()
    {
        Assert.Null(UneCampagne(objectif: null).Pourcentage);
    }

    [Fact]
    public void Ignore_des_chiffres_plus_anciens_que_ceux_deja_connus()
    {
        Campagne campagne = UneCampagne();
        campagne.MettreAJourCompteur(Montant.EnEuros(200), 5, Dates.Aujourdhui);

        // Une notification HelloAsso arrivée en retard, avec des chiffres d'il y a une heure.
        bool change = campagne.MettreAJourCompteur(Montant.EnEuros(100), 3, Dates.Aujourdhui.AddHours(-1));

        Assert.False(change);
        Assert.Equal(200m, campagne.Compteur.MontantCollecte.Euros);
        Assert.Equal(5, campagne.Compteur.Participants);
    }

    [Fact]
    public void Refuse_un_nombre_de_participants_negatif()
    {
        Assert.Throws<DomaineException>(
            () => UneCampagne().MettreAJourCompteur(Montant.Zero, -1, Dates.Aujourdhui));
    }

    [Fact]
    public void Cloturer_retire_la_campagne_de_la_une()
    {
        Campagne campagne = UneCampagne();
        campagne.MettreEnAvant();

        campagne.Cloturer();

        Assert.True(campagne.EstCloturee);
        Assert.False(campagne.EstMiseEnAvant);
    }

    [Fact]
    public void Une_campagne_cloturee_ne_peut_pas_etre_mise_en_avant()
    {
        Campagne campagne = UneCampagne();
        campagne.Cloturer();

        Assert.Throws<DomaineException>(campagne.MettreEnAvant);
    }
}